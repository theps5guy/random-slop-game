using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;
using HorrorTag.Core;
using HorrorTag.Horror;
using HorrorTag.Net;

namespace HorrorTag.AI
{
    public enum MonsterState { Idle, Patrol, Investigate, Chase, Search, Recover }

    /// <summary>
    /// Master-client authoritative monster controller.
    /// Put this on a scene-placed monster with a PhotonView and a baked NavMesh.
    /// Add this component to the PhotonView's Observed Components list.
    /// </summary>
    [RequireComponent(typeof(PhotonView), typeof(NavMeshAgent))]
    public class MonsterBrain : MonoBehaviourPunCallbacks, IPunObservable
    {
        public static readonly List<MonsterBrain> All = new List<MonsterBrain>();

        [Header("Profile and navigation")]
        public MonsterProfile profile;
        public Transform[] patrolPoints;
        public float patrolRadius = 12f;
        public float eyeHeight = 1.5f;
        public float destinationRefresh = 0.25f;
        public LayerMask sightMask = ~0;

        [Header("Optional feedback")]
        public AudioSource audioSource;
        public AudioClip investigateClip;
        public AudioClip chaseClip;
        public AudioClip recoverClip;
        public AudioClip lockerTellClip;

        public MonsterState State { get; private set; } = MonsterState.Idle;
        public int TargetActor { get; private set; }
        public float Speed => agent != null && agent.enabled ? agent.velocity.magnitude : remoteSpeed;

        NavMeshAgent agent;
        Vector3 homePosition;
        Vector3 lastKnownPosition;
        Vector3 investigatePosition;
        float stateSince, lastSeenTime, nextDestinationTime, searchEndsAt;
        float chaseStartedAt, unreachableSince, recoverUntil;
        float patrolWaitUntil;
        int lastKnownActor;
        int patrolIndex = -1;
        float remoteSpeed;
        Vector3 networkPosition;
        Quaternion networkRotation;
        bool gotNetworkState;
        readonly RaycastHit[] sightHits = new RaycastHit[24];

        HidingSpot checkingSpot;
        float checkingSince;
        bool checkingWillFind;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            homePosition = transform.position;
            networkPosition = transform.position;
            networkRotation = transform.rotation;
        }

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            NoiseSystem.NoiseEmitted += OnNoise;
            PlayerState.HiddenChanged += OnPlayerHiddenChanged;
        }

        void OnDisable()
        {
            All.Remove(this);
            NoiseSystem.NoiseEmitted -= OnNoise;
            PlayerState.HiddenChanged -= OnPlayerHiddenChanged;
        }

        void Start()
        {
            if (profile == null)
            {
                Debug.LogError("MonsterBrain: assign a MonsterProfile.", this);
                enabled = false;
                return;
            }

            // Scene-placed PhotonViews are controlled by the Master Client.
            if (PhotonNetwork.IsMasterClient)
            {
                ConfigureAuthority();
                SnapAgentToNavMesh();
            }
            else if (agent != null) agent.enabled = false;

            EnterState(MonsterState.Idle);
        }

        void ConfigureAuthority()
        {
            if (agent == null) return;
            if (!agent.enabled) agent.enabled = true;
            agent.speed = profile.walkSpeed * HorrorIntensity.MonsterSpeed;
            agent.acceleration = 18f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0.35f;
            agent.autoBraking = true;
            agent.updateRotation = true;
        }

        void Update()
        {
            if (!PhotonNetwork.IsMasterClient)
            {
                ApplyRemoteTransform();
                return;
            }

            if (agent == null || !agent.enabled) return;
            if (!agent.isOnNavMesh && !SnapAgentToNavMesh()) return;

            agent.speed = (State == MonsterState.Chase ? profile.runSpeed : profile.walkSpeed)
                          * HorrorIntensity.MonsterSpeed;

            var round = RoundManager.Instance;
            if (round == null || round.State != RoundState.Playing ||
                round.TimeInState < profile.activateAfterSeconds)
            {
                TargetActor = 0;
                checkingSpot = null;
                StopAndIdle();
                return;
            }

            if (State == MonsterState.Recover)
            {
                if (Time.time >= recoverUntil) EnterState(MonsterState.Patrol);
                return;
            }

            PlayerState visible = FindVisiblePlayer();
            if (visible != null)
            {
                int actor = visible.photonView.OwnerActorNr;
                lastKnownActor = actor;
                lastKnownPosition = GetHeadPosition(visible);
                lastSeenTime = Time.time;
                if (TargetActor != actor)
                {
                    TargetActor = actor;
                    chaseStartedAt = Time.time;
                    unreachableSince = 0f;
                    EnterState(MonsterState.Chase);
                    Play(chaseClip);
                }
                else if (State != MonsterState.Chase)
                {
                    chaseStartedAt = Time.time;
                    EnterState(MonsterState.Chase);
                }
            }

            switch (State)
            {
                case MonsterState.Idle:
                    EnterState(MonsterState.Patrol);
                    break;
                case MonsterState.Patrol:
                    UpdatePatrol();
                    break;
                case MonsterState.Investigate:
                    UpdateInvestigate();
                    break;
                case MonsterState.Chase:
                    UpdateChase();
                    break;
                case MonsterState.Search:
                    UpdateSearch();
                    break;
            }

            TryOpenNearbyDoor();
        }

        void ApplyRemoteTransform()
        {
            if (!gotNetworkState) return;
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, networkPosition, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, networkRotation, k);
        }

        PlayerState FindVisiblePlayer()
        {
            PlayerState best = null;
            float bestDistance = float.MaxValue;
            Vector3 origin = transform.position + Vector3.up * eyeHeight;

            foreach (var p in PlayerState.All)
            {
                if (p == null || p.photonView == null || p.IsDown || p.IsHidden ||
                    Time.time < p.ImmuneUntil) continue;

                Vector3 head = GetHeadPosition(p);
                if (SafeZone.Contains(head)) continue;

                float distance = Vector3.Distance(origin, head);
                var flashlight = p.GetComponent<Flashlight>();
                bool lightOn = flashlight != null && flashlight.IsOn;
                float senseScale = HorrorIntensity.MonsterSenses;
                float closeRange = profile.closeSenseRange * senseScale;
                bool visionAllowed = !profile.drawnToLight || lightOn;
                float range = profile.drawnToLight && lightOn
                    ? profile.lightSightRange * senseScale
                    : profile.sightRange * senseScale;

                bool detected = distance <= closeRange;
                if (!detected && !lightOn && distance <= profile.blindRange * senseScale)
                    detected = true;

                if (!detected && visionAllowed && distance <= range)
                {
                    Vector3 direction = (head - origin).normalized;
                    float angle = Vector3.Angle(transform.forward, direction);
                    if (angle <= profile.sightAngle * 0.5f &&
                        HasClearLineOfSight(origin, head, p))
                        detected = true;
                }

                if (detected && distance < bestDistance)
                {
                    best = p;
                    bestDistance = distance;
                }
            }
            return best;
        }

        bool HasClearLineOfSight(Vector3 origin, Vector3 targetPosition, PlayerState target)
        {
            Vector3 delta = targetPosition - origin;
            float distance = delta.magnitude;
            if (distance <= 0.01f) return true;

            int count = Physics.RaycastNonAlloc(origin, delta / distance, sightHits, distance,
                                                sightMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = sightHits[i].collider;
                if (collider == null) continue;
                Transform hitTransform = collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform) ||
                    hitTransform == target.transform || hitTransform.IsChildOf(target.transform))
                    continue;
                return false;
            }
            return true;
        }

        static Vector3 GetHeadPosition(PlayerState p)
        {
            var avatar = p.GetComponent<NetworkAvatar>();
            return avatar != null && avatar.headVisual != null
                ? avatar.HeadPosition
                : p.transform.position + Vector3.up * 1.5f;
        }

        void UpdatePatrol()
        {
            if (Time.time < patrolWaitUntil) return;
            if (agent.pathPending) return;
            if (agent.hasPath && agent.remainingDistance > agent.stoppingDistance + 0.2f) return;

            patrolWaitUntil = Time.time + profile.patrolPause;
            Vector3 point;
            if (patrolPoints != null && patrolPoints.Length > 0)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                if (patrolPoints[patrolIndex] == null) return;
                point = patrolPoints[patrolIndex].position;
            }
            else if (!TryRandomNavPoint(homePosition, patrolRadius, out point))
            {
                return;
            }
            SetDestination(point);
        }

        void UpdateInvestigate()
        {
            if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.2f))
            {
                EnterState(MonsterState.Search);
                searchEndsAt = Time.time + profile.searchSeconds;
                SetDestination(investigatePosition);
            }
        }

        void UpdateChase()
        {
            PlayerState target = FindPlayer(TargetActor);
            if (target == null || target.IsDown || target.IsHidden ||
                SafeZone.Contains(GetHeadPosition(target)))
            {
                BeginSearch();
                return;
            }

            Vector3 head = GetHeadPosition(target);
            float distance = Vector3.Distance(transform.position, head);
            if (Time.time >= nextDestinationTime)
            {
                nextDestinationTime = Time.time + destinationRefresh;
                lastKnownPosition = head;
                SetDestination(head);
            }

            // A short reaction delay and a climb-height rule keep catches readable and fair.
            float heightDifference = head.y - transform.position.y;
            if (Time.time - chaseStartedAt >= profile.reactionTime &&
                distance <= profile.catchDistance &&
                heightDifference <= profile.catchHeight &&
                heightDifference >= -1.5f)
            {
                target.Down();
                TargetActor = 0;
                recoverUntil = Time.time + profile.recoverSeconds;
                EnterState(MonsterState.Recover);
                Play(recoverClip);
                return;
            }

            if (agent.pathStatus == NavMeshPathStatus.PathPartial)
            {
                if (unreachableSince <= 0f) unreachableSince = Time.time;
                if (Time.time - unreachableSince >= profile.unreachableGiveUp)
                {
                    BeginSearch();
                    return;
                }
            }
            else unreachableSince = 0f;

            if (Time.time - lastSeenTime > profile.loseTrackSeconds)
                BeginSearch();
        }

        void BeginSearch()
        {
            TargetActor = 0;
            EnterState(MonsterState.Search);
            searchEndsAt = Time.time + profile.searchSeconds;
            SetDestination(lastKnownPosition);
            checkingSpot = null;
        }

        void UpdateSearch()
        {
            if (profile.checksHidingSpots && TryCheckHidingSpots()) return;

            if (Time.time >= searchEndsAt)
            {
                lastKnownActor = 0;
                EnterState(MonsterState.Patrol);
                return;
            }

            if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.25f))
            {
                if (TryRandomNavPoint(lastKnownPosition, profile.searchRadius, out Vector3 point))
                    SetDestination(point);
                else
                    searchEndsAt = Time.time;
            }
        }

        bool TryCheckHidingSpots()
        {
            if (checkingSpot == null)
            {
                foreach (var spot in HidingSpot.All)
                {
                    if (spot == null || !spot.Occupied) continue;
                    float d = Vector3.Distance(transform.position, spot.transform.position);
                    if (d > 1.6f) continue;

                    checkingSpot = spot;
                    checkingSince = Time.time;
                    bool witnessed = spot.OccupantActor == lastKnownActor &&
                                     Time.time - lastSeenTime <= profile.witnessSeconds;
                    checkingWillFind = witnessed || Random.value <= profile.blindCheckChance;
                    agent.isStopped = true;
                    Play(lockerTellClip);
                    break;
                }
            }

            if (checkingSpot == null) return false;
            if (Time.time - checkingSince < profile.checkTellSeconds) return true;

            if (checkingSpot != null && checkingSpot.Occupied && checkingWillFind &&
                PhotonNetwork.IsMasterClient)
            {
                int occupant = checkingSpot.OccupantActor;
                var player = FindPlayer(occupant);
                checkingSpot.ServerEject();
                if (player != null && !player.IsDown) player.Down();
            }

            checkingSpot = null;
            agent.isStopped = false;
            return false;
        }

        void OnNoise(Vector3 position, float loudness)
        {
            if (!PhotonNetwork.IsMasterClient || profile == null || State == MonsterState.Chase ||
                State == MonsterState.Recover) return;

            float range = profile.hearingRange * HorrorIntensity.MonsterSenses * loudness;
            if (range <= 0f || Vector3.Distance(transform.position, position) > range) return;

            investigatePosition = position;
            lastKnownPosition = position;
            EnterState(MonsterState.Investigate);
            SetDestination(position);
            Play(investigateClip);
        }

        void OnPlayerHiddenChanged(PlayerState player, bool hidden)
        {
            if (!PhotonNetwork.IsMasterClient || !hidden || player == null || player.photonView == null) return;
            int actor = player.photonView.OwnerActorNr;
            if (actor == TargetActor || actor == lastKnownActor)
            {
                lastKnownActor = actor;
                lastKnownPosition = GetHeadPosition(player);
                if (State == MonsterState.Chase) BeginSearch();
            }
        }

        void TryOpenNearbyDoor()
        {
            if (!profile.opensDoors || State != MonsterState.Chase) return;
            foreach (var door in Door.All)
            {
                if (door == null || door.IsOpen) continue;
                Vector3 toDoor = door.transform.position - transform.position;
                if (toDoor.magnitude > 1.5f) continue;
                if (Vector3.Dot(transform.forward, toDoor.normalized) < 0.15f) continue;
                door.ServerSet(true, false);
                break;
            }
        }

        bool SnapAgentToNavMesh()
        {
            if (agent == null || !agent.enabled) return false;
            if (agent.isOnNavMesh) return true;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                return agent.Warp(hit.position);
            return false;
        }

        void SetDestination(Vector3 point)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
        }

        bool TryRandomNavPoint(Vector3 centre, float radius, out Vector3 point)
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 circle = Random.insideUnitCircle * radius;
                Vector3 candidate = centre + new Vector3(circle.x, 0f, circle.y);
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                {
                    point = hit.position;
                    return true;
                }
            }
            point = centre;
            return false;
        }

        static PlayerState FindPlayer(int actor)
        {
            if (actor <= 0) return null;
            foreach (var p in PlayerState.All)
                if (p != null && p.photonView != null && p.photonView.OwnerActorNr == actor)
                    return p;
            return null;
        }

        void EnterState(MonsterState next)
        {
            State = next;
            stateSince = Time.time;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = next == MonsterState.Idle || next == MonsterState.Recover;
                if (next == MonsterState.Idle || next == MonsterState.Recover) agent.ResetPath();
            }
        }

        void StopAndIdle()
        {
            if (State != MonsterState.Idle) EnterState(MonsterState.Idle);
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
        }

        void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip, HorrorIntensity.LoudSfx);
        }

        public override void OnMasterClientSwitched(Photon.Realtime.Player newMasterClient)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                // The new master resumes control of the scene-placed monster.
                ConfigureAuthority();
                SnapAgentToNavMesh();
                if (State == MonsterState.Chase && TargetActor != 0) lastSeenTime = Time.time;
            }
            else if (agent != null && agent.enabled)
            {
                agent.enabled = false;
            }
        }

        public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
        {
            if (stream.IsWriting)
            {
                stream.SendNext((int)State);
                stream.SendNext(TargetActor);
                stream.SendNext(transform.position);
                stream.SendNext(transform.rotation);
                stream.SendNext(Speed);
            }
            else
            {
                State = (MonsterState)(int)stream.ReceiveNext();
                TargetActor = (int)stream.ReceiveNext();
                networkPosition = (Vector3)stream.ReceiveNext();
                networkRotation = (Quaternion)stream.ReceiveNext();
                remoteSpeed = (float)stream.ReceiveNext();
                gotNetworkState = true;
            }
        }
    }
}
