using System;
using UnityEngine;

namespace ShaderLabCourse.FuelTank
{
    /// <summary>
    /// GPU position-based SPH in tank coordinates (metres, seconds, Y up).
    /// The same unsorted particle buffer drives the surface and sphere views.
    /// </summary>
    public sealed class TankSph : IDisposable
    {
        public const float Spacing = 0.06f;
        public const float FixedStep = 1f / 120f;
        const int BayWidth = 16, Layers = 19, Depth = 33;
        public const int Capacity = 4 * BayWidth * Layers * Depth;
        // Geometric capacity in litres: subtract the plates, then restore the apertures.
        public const float CapacityLitres = 1000*(4*1.18f*2 -
            3*.06f*(2*1.18f - 3*Mathf.PI*.212f*.176f - .16f*.44f));
        public const float UnitLitres = CapacityLitres/Capacity;
        public const float VolumeScale = UnitLitres/(1000*Spacing*Spacing*Spacing);
        const int Iterations = 2;
        // 34 x 10 x 17 cells at h = 2 * spacing, rounded up to whole scan blocks.
        const int Cells = 34 * 10 * 17;
        const int Blocks = (Cells + 255) / 256;
        public ComputeBuffer Particles { get; private set; }
        public int Count { get; private set; }

        ComputeShader program;
        readonly Vector4[] lattice;
        ComputeBuffer velocity, predicted, packed, response, histogram, offsets, totals;
        int predict, scan, finishScan, scatter, constraint, correct;
        int particleGroups;
        static readonly int ForceAndTime = Shader.PropertyToID("_ForceAndTime");
        static readonly int Commit = Shader.PropertyToID("_Commit");

        public TankSph(float fill, bool banked)
        {
            if (!SystemInfo.supportsComputeShaders)
                throw new NotSupportedException("TankSph requires GPU compute support.");
            var source = Resources.Load<ComputeShader>("TankSph");
            if (!source) throw new InvalidOperationException("Missing Resources/TankSph.compute");
            if (float.IsNaN(fill) || float.IsInfinity(fill))
                throw new ArgumentOutOfRangeException(nameof(fill));

            lattice = MakeLattice();
            var seed = Seed(fill, banked);
            try
            {
                // Each simulation owns kernel bindings. A restart never mutates a
                // different tank or the imported ComputeShader resource.
                program = UnityEngine.Object.Instantiate(source);
                program.hideFlags = HideFlags.HideAndDontSave;
                Particles = new ComputeBuffer(Capacity, 16);
                velocity = new ComputeBuffer(Capacity, 16);
                predicted = new ComputeBuffer(Capacity, 16);
                packed = new ComputeBuffer(Capacity, 16);
                response = new ComputeBuffer(Capacity, 16);
                histogram = new ComputeBuffer(Blocks * 256, 4);
                offsets = new ComputeBuffer(Blocks * 256, 4);
                totals = new ComputeBuffer(Blocks, 4);
                if (seed.Length > 0) Particles.SetData(seed);
                velocity.SetData(new Vector4[Capacity]);
                histogram.SetData(new uint[Blocks * 256]);

                predict = program.FindKernel("Predict");
                scan = program.FindKernel("ScanCells");
                finishScan = program.FindKernel("FinishScan");
                scatter = program.FindKernel("Scatter");
                constraint = program.FindKernel("DensityConstraint");
                correct = program.FindKernel("Correct");
                SetCount(seed.Length);
                program.SetFloat("_VolumeScale",VolumeScale);
                program.SetBuffer(predict, "_Particles", Particles);
                program.SetBuffer(predict, "_Velocity", velocity);
                program.SetBuffer(predict, "_Predicted", predicted);
                program.SetBuffer(predict, "_Histogram", histogram);

                program.SetBuffer(scan, "_Histogram", histogram);
                program.SetBuffer(scan, "_Offsets", offsets);
                program.SetBuffer(scan, "_Totals", totals);
                program.SetBuffer(finishScan, "_Offsets", offsets);
                program.SetBuffer(finishScan, "_Totals", totals);

                program.SetBuffer(scatter, "_Predicted", predicted);
                program.SetBuffer(scatter, "_Offsets", offsets);
                program.SetBuffer(scatter, "_Packed", packed);
                program.SetBuffer(constraint, "_Particles", Particles);
                program.SetBuffer(constraint, "_Offsets", offsets);
                program.SetBuffer(constraint, "_Packed", packed);
                program.SetBuffer(constraint, "_Response", response);

                program.SetBuffer(correct, "_Offsets", offsets);
                program.SetBuffer(correct, "_Packed", packed);
                program.SetBuffer(correct, "_Response", response);
                program.SetBuffer(correct, "_Particles", Particles);
                program.SetBuffer(correct, "_Velocity", velocity);
                program.SetBuffer(correct, "_Predicted", predicted);
                program.SetBuffer(correct, "_Histogram", histogram);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        void SetCount(int count)
        {
            Count = count;
            program.SetInt("_Count", count);
            particleGroups = (count + 127) / 128;
        }

        static float Left(int bay) => -2f + bay + (bay == 0 ? .0301f : .0601f);
        static float Right(int bay) => -1f + bay - (bay == 3 ? .0301f : .0601f);

        static Vector4[] MakeLattice()
        {
            const int nx = BayWidth, ny = Layers, nz = Depth;
            var slots = new Vector4[Capacity];
            var rng = new System.Random(11377);
            float Jitter() => ((float)rng.NextDouble() - 0.5f) * 0.0024f;
            int n = 0;
            for (int bay = 0; bay < 4; ++bay)
            {
                float left = Left(bay), right = Right(bay);
                for (int y = 0; y < ny; ++y)
                for (int z = 0; z < nz; ++z)
                for (int x = 0; x < nx; ++x)
                {
                    float px = Mathf.Clamp(Mathf.Lerp(left, right, x / (nx - 1f)) + Jitter(), left, right);
                    float py = Mathf.Clamp((y + .5f) * 1.18f / ny + Jitter(), .03f, 1.15f);
                    float pz = Mathf.Clamp(-1f + (z + .5f) * 2f / nz + Jitter(), -.97f, .97f);
                    slots[n++] = new Vector4(px, py, pz, 0);
                }
            }
            return slots;
        }

        // Fill from a free surface, then release. A bank is a one-time initial
        // condition: subsequent motion is determined solely by the solver.
        Vector4[] Seed(float fill, bool banked)
        {
            int count = Mathf.RoundToInt(Mathf.Clamp01(fill) * Capacity);
            if (count == 0) return Array.Empty<Vector4>();
            var priority = new float[Capacity];
            for (int i = 0; i < Capacity; ++i)
            {
                Vector4 p = lattice[i];
                priority[i] = banked ? .86f * p.y / 1.18f - p.x + .026f * Mathf.Sin(6 * p.z + 3 * p.y) : p.y;
            }
            // Rank occupied sites, but keep their spatial order in the public buffer.
            var sorted = (float[])priority.Clone();
            Array.Sort(sorted);
            var particles = new Vector4[count];
            float threshold = sorted[count - 1];
            int k = 0;
            for (int i = 0; i < Capacity && k < count; ++i)
                if (priority[i] <= threshold) particles[k++] = lattice[i];
            return particles;
        }

        /// <summary>
        /// Remove an exact number of equal-mass particles, up to the remaining
        /// contents. This manual action synchronizes the GPU once per readback.
        /// </summary>
        public int Drain(int requested)
        {
            if (Particles == null) throw new ObjectDisposedException(nameof(TankSph));
            int removed = Mathf.Clamp(requested, 0, Count);
            if (removed == 0) return 0;
            if (removed < Count)
            {
                var positions = new Vector4[Count];
                var velocities = new Vector4[Count];
                Particles.GetData(positions, 0, 0, Count);
                velocity.GetData(velocities, 0, 0, Count);
                var priority = new float[Count];
                var order = new int[Count];
                for (int i = 0; i < Count; ++i)
                {
                    Vector4 p = positions[i];
                    float dx = p.x - Mathf.Floor(p.x) - .5f;
                    // Prefer low particles near any of the four centreline sumps.
                    // Even at a corner the bias is less than one lattice layer.
                    priority[i] = p.y + .04f * (dx * dx + p.z * p.z);
                    order[i] = i;
                }
                Array.Sort(priority, order);
                var discard = new bool[Count];
                for (int i = 0; i < removed; ++i) discard[order[i]] = true;
                int kept = 0;
                for (int i = 0; i < Count; ++i)
                {
                    if (discard[i]) continue;
                    positions[kept] = positions[i];
                    velocities[kept++] = velocities[i];
                }
                Particles.SetData(positions, 0, 0, kept);
                velocity.SetData(velocities, 0, 0, kept);
            }
            // ScanCells clears the histogram before the final Correct. Predict
            // will rebuild the grid from the compacted live prefix on next Step.
            SetCount(Count - removed);
            return removed;
        }

        /// <summary>
        /// Add fuel at vacant lattice sites, preserving all live particles and
        /// their velocities. With little free space, admit only what fits.
        /// </summary>
        public int Refill(int requested)
        {
            if (Particles == null) throw new ObjectDisposedException(nameof(TankSph));
            int target = Mathf.Clamp(requested, 0, Capacity - Count);
            if (target == 0) return 0;
            var positions = new Vector4[Count];
            if (Count > 0) Particles.GetData(positions, 0, 0, Count);

            // Project each live particle onto the regular lattice. A 3x3x3
            // stencil includes all sites within the safety radius. Adjacent
            // bays' nearest sites are at least 60 mm past the baffle centre.
            var clearanceSq = new float[Capacity];
            for (int i = 0; i < Capacity; ++i) clearanceSq[i] = Spacing * Spacing;
            foreach (Vector4 p in positions)
            {
                int bay = Mathf.Clamp(Mathf.FloorToInt(p.x) + 2, 0, 3);
                int cx = Mathf.RoundToInt((p.x - Left(bay)) * (BayWidth - 1) / (Right(bay) - Left(bay)));
                int cy = Mathf.FloorToInt(p.y * Layers / 1.18f);
                int cz = Mathf.FloorToInt((p.z + 1f) * Depth * .5f);
                for (int y = Math.Max(0, cy - 1); y <= Math.Min(Layers - 1, cy + 1); ++y)
                for (int z = Math.Max(0, cz - 1); z <= Math.Min(Depth - 1, cz + 1); ++z)
                for (int x = Math.Max(0, cx - 1); x <= Math.Min(BayWidth - 1, cx + 1); ++x)
                {
                    int i = ((bay * Layers + y) * Depth + z) * BayWidth + x;
                    Vector3 d = (Vector3)lattice[i] - (Vector3)p;
                    clearanceSq[i] = Mathf.Min(clearanceSq[i], d.sqrMagnitude);
                }
            }

            // First choose the lowest clear sites. Relax the gap only if needed
            // and never below the solver's 0.422 H soft separation distance.
            var priority = new float[Capacity];
            var order = new int[Capacity];
            int vacant = 0;
            for (int i = 0; i < Capacity; ++i)
            {
                if (clearanceSq[i] < .051f * .051f) continue;
                priority[vacant] = lattice[i].y + (clearanceSq[i] < .056f * .056f ? 2f : 0f);
                order[vacant++] = i;
            }
            int added = Math.Min(target, vacant);
            if (added == 0) return 0;
            Array.Sort(priority, order, 0, vacant);
            var injected = new Vector4[added];
            for (int i = 0; i < added; ++i) injected[i] = lattice[order[i]];
            Particles.SetData(injected, 0, Count, added);
            velocity.SetData(new Vector4[added], 0, Count, added);
            SetCount(Count + added);
            return added;
        }

        public void Step(float dt, Vector3 effectiveGravity)
        {
            if (Particles == null) throw new ObjectDisposedException(nameof(TankSph));
            if (Count == 0 || !(dt > 0f) || float.IsInfinity(dt)) return;
            if (float.IsNaN(effectiveGravity.sqrMagnitude) || float.IsInfinity(effectiveGravity.sqrMagnitude))
                throw new ArgumentOutOfRangeException(nameof(effectiveGravity));
            // Preserve the requested duration when splitting into stable substeps.
            if (dt > 1) throw new ArgumentOutOfRangeException(nameof(dt));
            int steps = Mathf.Max(1,Mathf.CeilToInt(2*dt / FixedStep));
            float substep = dt / steps;
            program.SetVector(ForceAndTime, new Vector4(effectiveGravity.x, effectiveGravity.y, effectiveGravity.z, substep));
            for (int s = 0; s < steps; s++)
            {
                program.Dispatch(predict, particleGroups, 1, 1);
                for (int i = 0; i < Iterations; ++i)
                {
                    program.Dispatch(scan, Blocks, 1, 1);
                    program.Dispatch(finishScan, Blocks, 1, 1);
                    program.Dispatch(scatter, particleGroups, 1, 1);
                    program.Dispatch(constraint, particleGroups, 1, 1);
                    program.SetInt(Commit, i == Iterations - 1 ? 1 : 0);
                    program.Dispatch(correct, particleGroups, 1, 1);
                }
            }
        }

        public void Dispose()
        {
            Particles?.Release(); Particles = null;
            velocity?.Release(); velocity = null;
            predicted?.Release(); predicted = null;
            packed?.Release(); packed = null;
            response?.Release(); response = null;
            histogram?.Release(); histogram = null;
            offsets?.Release(); offsets = null;
            totals?.Release(); totals = null;
            if (!program) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(program);
            else UnityEngine.Object.DestroyImmediate(program);
            program = null;
        }
    }
}
