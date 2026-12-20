using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MeuPequenoReino.Gallery
{
    /// <summary>
    /// Lightweight per-animal organic behavior state machine.
    /// Manages Idle, Wander, GrazeOrPeck, Rest, Swim, Fly, and ReturnHome transitions,
    /// stride-matched animation timing (zero foot sliding), loose group cohesion,
    /// anti-overlap separation, species-appropriate day/night modulation, and ReducedMotion freezing.
    /// Consumes ONLY the ecosystem's isolated System.Random (never UnityEngine.Random or trial RNG).
    /// </summary>
    public sealed class VillageAnimalAgent
    {
        private readonly VillageAnimalSpeciesProfile profile;
        private readonly Transform root;
        private readonly SpriteRenderer bodyRenderer;
        private readonly SpriteRenderer flightShadow;
        private readonly SortingGroup sortingGroup;
        private readonly Vector2Int homeCell;
        private readonly int zoneRadius;
        private readonly bool restrictInside;
        private readonly bool restrictOutside;

        private readonly float speedMultiplier;
        private readonly float nightPhaseOffset;
        private readonly List<Vector2Int> activePath = new(16);

        private Vector2Int currentCell;
        private Vector3 worldPosition;
        private AnimalBehaviorState state;
        private float stateTimer;
        private int pathStepIndex;
        private Vector3 segmentStart;
        private Vector3 segmentEnd;
        private float segmentProgress;
        private float segmentDuration;
        private float activeMoveSpeed;
        private float animElapsed;
        private AnimalFacing facing = AnimalFacing.SouthEast;
        private float flightHeight;
        private int transitionCount;

        public VillageAnimalSpeciesProfile Profile => profile;
        public Transform Root => root;
        public Vector2Int CurrentCell => currentCell;
        public Vector2Int HomeCell => homeCell;
        public Vector3 WorldPosition => worldPosition;
        public AnimalBehaviorState State => state;
        public AnimalFacing Facing => facing;
        public float FlightHeight => flightHeight;
        public int TransitionCount => transitionCount;
        public bool IsActive => root != null && root.gameObject.activeInHierarchy;

        public VillageAnimalAgent(
            VillageAnimalSpeciesProfile profile,
            Transform root,
            SpriteRenderer bodyRenderer,
            SortingGroup sortingGroup,
            Vector2Int spawnCell,
            Vector2Int homeCell,
            int zoneRadius,
            bool restrictInside,
            bool restrictOutside,
            System.Random rng, SpriteRenderer flightShadow = null)
        {
            this.profile = profile;
            this.root = root;
            this.bodyRenderer = bodyRenderer;
            this.flightShadow = flightShadow;
            this.sortingGroup = sortingGroup;
            this.currentCell = spawnCell;
            this.homeCell = homeCell;
            this.zoneRadius = Mathf.Max(2, zoneRadius);
            this.restrictInside = restrictInside;
            this.restrictOutside = restrictOutside;

            speedMultiplier = 0.88f + (float)rng.NextDouble() * 0.26f;
            nightPhaseOffset = -0.22f + (float)rng.NextDouble() * 0.44f;
            facing = rng.Next(2) == 0 ? AnimalFacing.SouthEast : AnimalFacing.SouthWest;
            worldPosition = root.position;

            // Desynchronize initial states so animals never move in unison
            double roll = rng.NextDouble();
            if (profile.preferWater)
                EnterState(roll < 0.5 ? AnimalBehaviorState.Idle : AnimalBehaviorState.Rest, rng, 0f);
            else if (roll < 0.45)
                EnterState(AnimalBehaviorState.Idle, rng, 0f);
            else if (roll < 0.80)
                EnterState(AnimalBehaviorState.GrazeOrPeck, rng, 0f);
            else
                EnterState(AnimalBehaviorState.Rest, rng, 0f);

            stateTimer *= 0.35f + (float)rng.NextDouble() * 0.65f;
            ApplyVisuals(0f);
        }

        public void SyncToCell(VillageAnimalHabitatGrid grid, Vector2Int cell)
        {
            currentCell = cell;
            worldPosition = grid.CellToWorld(cell);
            flightHeight = 0f;
            activePath.Clear();
            if (root != null)
                root.position = worldPosition;
            ApplyVisuals(0f);
        }

        public void Tick(
            float dt,
            float nightFactor,
            bool reducedMotion,
            bool allowDecisionBudget,
            VillageAnimalHabitatGrid grid,
            IReadOnlyList<VillageAnimalAgent> peers,
            System.Random rng)
        {
            if (root == null || !root.gameObject.activeInHierarchy)
                return;

            // Reduced motion: freeze nonessential locomotion & animation cleanly in place with zero popping.
            if (reducedMotion)
                return;

            if (dt <= 0f)
                return;

            float effectiveNight = Mathf.Clamp01(nightFactor + nightPhaseOffset * 0.35f);

            if (state == AnimalBehaviorState.Wander || state == AnimalBehaviorState.Swim || state == AnimalBehaviorState.ReturnHome)
            {
                TickPathMovement(dt, effectiveNight, grid, peers, rng);
            }
            else if (state == AnimalBehaviorState.Fly)
            {
                TickFlight(dt, effectiveNight, grid, rng);
            }
            else
            {
                stateTimer -= dt;
                animElapsed += dt * profile.ResolveBaseFps(state);
                if (stateTimer <= 0f && allowDecisionBudget)
                    ChooseNextBehavior(effectiveNight, grid, peers, rng);
            }

            ApplyVisuals(dt);
        }

        private void TickPathMovement(
            float dt,
            float effectiveNight,
            VillageAnimalHabitatGrid grid,
            IReadOnlyList<VillageAnimalAgent> peers,
            System.Random rng)
        {
            if (activePath.Count < 2 || pathStepIndex >= activePath.Count)
            {
                EnterState(AnimalBehaviorState.Idle, rng, effectiveNight);
                return;
            }

            // Modulate speed smoothly at night for diurnal animals
            float nightScale = Mathf.Lerp(1f, profile.nightSpeedScale, effectiveNight * profile.nightRestBias);
            float stepDt = dt * nightScale;
            segmentProgress += segmentDuration > 0.001f ? stepDt / segmentDuration : 1f;

            // Gentle separation pause if another ground/water animal is directly occupying the target cell
            Vector3 candidatePos = Vector3.Lerp(segmentStart, segmentEnd, Mathf.Clamp01(segmentProgress));
            if (segmentProgress > 0.45f && IsCrowdedAt(candidatePos, peers))
            {
                activePath.Clear();
                EnterState(AnimalBehaviorState.Idle, rng, effectiveNight);
                return;
            }

            worldPosition = candidatePos;
            float movedUnits = activeMoveSpeed * stepDt;
            var frames = profile.ResolveFrames(state, facing);
            float frameStep = frames.Length > 1
                ? movedUnits * profile.strideCyclesPerUnit * frames.Length
                : stepDt * profile.ResolveBaseFps(state);
            animElapsed += Mathf.Max(frameStep, stepDt * 1.5f);

            if (segmentProgress >= 1f)
            {
                currentCell = activePath[pathStepIndex];
                worldPosition = segmentEnd;
                pathStepIndex++;
                if (pathStepIndex >= activePath.Count)
                {
                    activePath.Clear();
                    // Natural post-movement pause: graze/peck, rest, or brief idle
                    double afterRoll = rng.NextDouble();
                    if (effectiveNight * profile.nightRestBias > 0.55f && afterRoll < 0.65)
                        EnterState(AnimalBehaviorState.Rest, rng, effectiveNight);
                    else if (afterRoll < profile.grazeOrPeckWeight + 0.15f)
                        EnterState(AnimalBehaviorState.GrazeOrPeck, rng, effectiveNight);
                    else
                        EnterState(AnimalBehaviorState.Idle, rng, effectiveNight);
                }
                else
                {
                    PrepareNextSegment(grid);
                }
            }
        }

        private void TickFlight(float dt, float effectiveNight, VillageAnimalHabitatGrid grid, System.Random rng)
        {
            segmentProgress += segmentDuration > 0.001f ? dt / segmentDuration : 1f;
            float t = Mathf.Clamp01(segmentProgress);
            worldPosition = Vector3.Lerp(segmentStart, segmentEnd, t);
            // Smooth parabolic flight arc: takeoff -> glide -> gentle landing
            flightHeight = Mathf.Sin(t * Mathf.PI) * profile.flightApexHeight;
            animElapsed += dt * profile.flyFps;

            if (t >= 1f)
            {
                flightHeight = 0f;
                worldPosition = segmentEnd;
                currentCell = activePath.Count > 0 ? activePath[^1] : currentCell;
                activePath.Clear();
                EnterState(AnimalBehaviorState.Idle, rng, effectiveNight);
            }
        }

        private void ChooseNextBehavior(
            float effectiveNight,
            VillageAnimalHabitatGrid grid,
            IReadOnlyList<VillageAnimalAgent> peers,
            System.Random rng)
        {
            // 1. Check whether animal drifted outside its preferred habitat radius -> ReturnHome
            float distFromHome = Vector2Int.Distance(currentCell, homeCell);
            if (distFromHome > profile.preferredHabitatRadius * 1.15f)
            {
                if (TryStartMoveToward(homeCell, AnimalBehaviorState.ReturnHome, grid, rng))
                    return;
            }

            // 2. Diurnal nighttime calm bias: rest more frequently and keep movements short & quiet
            float nightCalm = effectiveNight * profile.nightRestBias;
            double roll = rng.NextDouble();
            float restChance = Mathf.Clamp01(profile.restWeight + nightCalm * 0.58f);
            float actionChance = Mathf.Clamp01(profile.grazeOrPeckWeight * (1f - nightCalm * 0.65f));
            float moveChance = Mathf.Clamp01(0.55f * (1f - nightCalm * 0.70f));

            if (state != AnimalBehaviorState.Rest && roll < restChance)
            {
                EnterState(AnimalBehaviorState.Rest, rng, effectiveNight);
                return;
            }

            if (state != AnimalBehaviorState.GrazeOrPeck && roll < restChance + actionChance)
            {
                EnterState(AnimalBehaviorState.GrazeOrPeck, rng, effectiveNight);
                return;
            }

            // 3. Bird occasional flight between valid dry perches (suppressed at night)
            if (profile.canFly && nightCalm < 0.45f && rng.NextDouble() < profile.flyWeight)
            {
                if (TryStartFlight(grid, rng))
                    return;
            }

            // 4. Organic local wander or swim
            if (rng.NextDouble() < moveChance + 0.25f)
            {
                if (TryStartOrganicMove(effectiveNight, grid, peers, rng))
                    return;
            }

            EnterState(AnimalBehaviorState.Idle, rng, effectiveNight);
        }

        private bool TryStartOrganicMove(
            float effectiveNight,
            VillageAnimalHabitatGrid grid,
            IReadOnlyList<VillageAnimalAgent> peers,
            System.Random rng)
        {
            // Loose group cohesion: occasionally bias destination slightly toward a same-species peer
            Vector2Int biasAnchor = homeCell;
            if (profile.cohesionStrength > 0.01f && rng.NextDouble() < profile.cohesionStrength)
            {
                for (int i = 0; i < peers.Count; i++)
                {
                    var peer = peers[i];
                    if (peer == this || peer.profile != profile || !peer.IsActive)
                        continue;
                    float d = Vector3.Distance(worldPosition, peer.worldPosition);
                    if (d > profile.separationRadius * 1.4f && d <= profile.cohesionRadius)
                    {
                        biasAnchor = peer.currentCell;
                        break;
                    }
                }
            }

            int maxSteps = effectiveNight * profile.nightRestBias > 0.5f
                ? Mathf.Max(1, profile.wanderStepsRange.x)
                : rng.Next(profile.wanderStepsRange.x, profile.wanderStepsRange.y + 1);

            for (int attempt = 0; attempt < 8; attempt++)
            {
                int dx = rng.Next(-maxSteps, maxSteps + 1);
                int dy = rng.Next(-maxSteps, maxSteps + 1);
                if (dx == 0 && dy == 0)
                    continue;

                Vector2Int target = attempt < 5 ? currentCell + new Vector2Int(dx, dy) : biasAnchor + new Vector2Int(dx, dy);
                if (Vector2Int.Distance(target, homeCell) > zoneRadius + (profile.kind == AnimalSpeciesKind.Duck ? 0 : 1))
                    continue;
                if (restrictInside && !grid.IsInsideVillagePerimeter(target))
                    continue;
                if (restrictOutside && grid.IsInsideVillagePerimeter(target))
                    continue;
                if (!grid.IsValidHabitatCell(profile, target))
                    continue;

                var moveState = (profile.preferWater && grid.IsWaterCell(target))
                    ? AnimalBehaviorState.Swim
                    : AnimalBehaviorState.Wander;

                if (TryStartMoveToward(target, moveState, grid, rng))
                    return true;
            }

            return false;
        }

        private bool TryStartMoveToward(
            Vector2Int targetCell,
            AnimalBehaviorState moveState,
            VillageAnimalHabitatGrid grid,
            System.Random rng)
        {
            if (targetCell == currentCell || !grid.TryFindShortPath(profile, currentCell, targetCell, activePath, maxExpandedNodes: 64))
                return false;

            // Extra defense-in-depth invariant check: every cell in path must respect species perimeter rule
            for (int i = 0; i < activePath.Count; i++)
            {
                if ((!profile.CanInhabitVillageInterior && grid.IsInsideVillagePerimeter(activePath[i])) ||
                    (profile.kind == AnimalSpeciesKind.Duck && Vector2Int.Distance(activePath[i], homeCell) > zoneRadius))
                {
                    activePath.Clear();
                    return false;
                }
            }

            activeMoveSpeed = Mathf.Lerp(profile.walkSpeedRange.x, profile.walkSpeedRange.y, (float)rng.NextDouble()) * speedMultiplier;
            pathStepIndex = 1;
            state = moveState;
            transitionCount++;
            PrepareNextSegment(grid);
            return true;
        }

        private bool TryStartFlight(VillageAnimalHabitatGrid grid, System.Random rng)
        {
            int reach = Mathf.Clamp(zoneRadius, 3, 7);
            for (int attempt = 0; attempt < 10; attempt++)
            {
                int dx = rng.Next(-reach, reach + 1);
                int dy = rng.Next(-reach, reach + 1);
                if (dx * dx + dy * dy < 6)
                    continue;

                Vector2Int target = homeCell + new Vector2Int(dx, dy);
                if (restrictInside && !grid.IsInsideVillagePerimeter(target))
                    continue;
                if (restrictOutside && grid.IsInsideVillagePerimeter(target))
                    continue;
                if (!grid.IsValidHabitatCell(profile, target))
                    continue;

                activePath.Clear();
                activePath.Add(currentCell);
                activePath.Add(target);
                segmentStart = worldPosition;
                segmentEnd = grid.CellToWorld(target);
                float dist = Vector3.Distance(segmentStart, segmentEnd);
                float flySpeed = Mathf.Lerp(profile.flySpeedRange.x, profile.flySpeedRange.y, (float)rng.NextDouble()) * speedMultiplier;
                segmentDuration = Mathf.Max(0.45f, dist / Mathf.Max(0.25f, flySpeed));
                segmentProgress = 0f;
                flightHeight = 0f;
                facing = ResolveFacing(segmentEnd - segmentStart, facing);

                state = AnimalBehaviorState.Fly;
                transitionCount++;
                return true;
            }
            return false;
        }

        private void PrepareNextSegment(VillageAnimalHabitatGrid grid)
        {
            segmentStart = worldPosition;
            segmentEnd = grid.CellToWorld(activePath[pathStepIndex]);
            float dist = Vector3.Distance(segmentStart, segmentEnd);
            segmentDuration = Mathf.Max(0.1f, dist / Mathf.Max(0.05f, activeMoveSpeed));
            segmentProgress = 0f;
            facing = ResolveFacing(segmentEnd - segmentStart, facing);
        }

        public static AnimalFacing ResolveFacing(Vector2 movement, AnimalFacing previous)
        {
            // Retain the previous axis near straight/zero displacements. Facing is
            // evaluated only when a real segment begins, never from visual bobbing.
            if (movement.sqrMagnitude < 0.000025f) return previous;
            float tolerance = movement.magnitude * 0.12f;
            bool right = previous is AnimalFacing.SouthEast or AnimalFacing.NorthEast;
            bool north = previous is AnimalFacing.NorthEast or AnimalFacing.NorthWest;
            if (Mathf.Abs(movement.x) > tolerance) right = movement.x > 0f;
            if (Mathf.Abs(movement.y) > tolerance) north = movement.y > 0f;
            if (north) return right ? AnimalFacing.NorthEast : AnimalFacing.NorthWest;
            return right ? AnimalFacing.SouthEast : AnimalFacing.SouthWest;
        }

        private void EnterState(AnimalBehaviorState next, System.Random rng, float effectiveNight)
        {
            state = next;
            flightHeight = 0f;
            transitionCount++;

            Vector2 range = next switch
            {
                AnimalBehaviorState.GrazeOrPeck => profile.actionDurationRange,
                AnimalBehaviorState.Rest => profile.restDurationRange,
                _ => profile.idleDurationRange
            };
            float baseDur = Mathf.Lerp(range.x, range.y, (float)rng.NextDouble());
            if (next == AnimalBehaviorState.Rest && effectiveNight > 0.35f)
                baseDur *= 1f + effectiveNight * profile.nightRestBias * 0.75f;
            stateTimer = baseDur;
        }

        private bool IsCrowdedAt(Vector3 pos, IReadOnlyList<VillageAnimalAgent> peers)
        {
            float sepSq = profile.separationRadius * profile.separationRadius;
            for (int i = 0; i < peers.Count; i++)
            {
                var other = peers[i];
                if (other == this || !other.IsActive || other.State == AnimalBehaviorState.Fly)
                    continue;
                if ((other.worldPosition - pos).sqrMagnitude < sepSq)
                    return true;
            }
            return false;
        }

        private void ApplyVisuals(float dt)
        {
            if (root == null)
                return;

            root.position = worldPosition;

            if (bodyRenderer != null)
            {
                var frames = profile.ResolveFrames(state, facing);
                if (state == AnimalBehaviorState.Fly && segmentProgress >= 0.82f)
                {
                    var landing = profile.ResolveLandingFrames(facing);
                    if (landing is { Length: > 0 }) frames = landing;
                }
                if (frames.Length > 0)
                    bodyRenderer.sprite = frames[Mathf.FloorToInt(animElapsed) % frames.Length];

                bool facingRight = facing is AnimalFacing.SouthEast or AnimalFacing.NorthEast;
                bool hasNorthArt = (facing is AnimalFacing.NorthEast or AnimalFacing.NorthWest) &&
                    !ReferenceEquals(frames, profile.ResolveFrames(state)) &&
                    !ReferenceEquals(frames, profile.landingFrames);
                bodyRenderer.flipX = hasNorthArt || profile.spritesFaceRightByDefault ? !facingRight : facingRight;
                bodyRenderer.color = profile.tint;

                // Subtle organic posture cues when using placeholder sprites (resting slightly lower, pecking subtle dip, flight height)
                float postureY = flightHeight;
                float scaleY = profile.visualScale;
                if (state == AnimalBehaviorState.Rest && profile.kind != AnimalSpeciesKind.Duck && profile.kind != AnimalSpeciesKind.Bird)
                {
                    postureY -= 0.015f;
                    scaleY *= 0.88f;
                }
                else if (state == AnimalBehaviorState.GrazeOrPeck && frames.Length <= 1)
                {
                    postureY -= Mathf.Abs(Mathf.Sin(animElapsed * 0.9f)) * 0.02f;
                }

                bodyRenderer.transform.localScale = new Vector3(profile.visualScale, scaleY, 1f);
                float groundOffset = VillagePrototype.SpriteGroundOffset(bodyRenderer);
                bodyRenderer.transform.localPosition = new Vector3(profile.spriteOffset.x, profile.spriteOffset.y + groundOffset + postureY, 0f);
            }

            if (flightShadow != null)
            {
                float height01 = Mathf.Clamp01(flightHeight / Mathf.Max(.01f, profile.flightApexHeight));
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.005f, .14f, flightHeight));
                flightShadow.enabled = state == AnimalBehaviorState.Fly && fade > 0f;
                flightShadow.color = new Color(.14f, .12f, .08f, Mathf.Lerp(.27f, .15f, height01) * fade);
                flightShadow.transform.localScale = Vector3.one * Mathf.Lerp(.70f, 1.0f, height01);
            }

            if (sortingGroup != null)
            {
                int baseOrder = VillagePrototype.GroundOrder(worldPosition.y);
                sortingGroup.sortingOrder = baseOrder;
            }
        }
    }
}
