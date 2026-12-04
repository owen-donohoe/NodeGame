using UnityEngine;
using UnityEngine.UIElements;

namespace NodeWar.UI
{
    public class ResourceRing : VisualElement
    {
        private const float SegmentGapDegrees = 5f;
        private float skinThickness;
        private const int WaveSlices = 3;

        // Tick period while something is moving. Paused otherwise.
        private const long TickMilliseconds = 16;

        // Middle ring: value x0.85, saturation x1.15. Inner: x0.7 / x1.3.
        private const float MiddleValueScale = 0.85f;
        private const float MiddleSaturationScale = 1.15f;
        private const float InnerValueScale = 0.7f;
        private const float InnerSaturationScale = 1.3f;

        private Color colorCritical = Color.gray;
        private Color colorLow = Color.gray;
        private Color colorWarn = Color.gray;
        private Color colorOk = Color.gray;
        private Color colorGood = Color.gray;
        private Color colorRich = Color.gray;
        private Color colorGhost = new Color(1f, 1f, 1f, 0.6f);
        private Color colorPending = new Color(1f, 1f, 1f, 0.3f);
        private int currentValue;
        private bool hasValue;

        // The lit arc's leading edge, and the sweep carrying it to currentValue.
        private float shownValue;
        private float fillFrom;
        private float fillElapsed;
        private float fillSeconds;

        // The white band's outer edge, and where the spend that left it stood.
        // ghostFrom no higher than currentValue means nothing is outstanding.
        private float ghostValue;
        private float ghostFrom;
        private float ghostElapsed;

        // Production in flight, nearest to landing first: job i fills the
        // segment at unit currentValue + i. Written whole by SetProduction,
        // never animated here - the progress is the simulation's, not a curve.
        private readonly float[] production = new float[ResourceProduction.MaxInFlight];
        private int productionCount;

        // The cap this resource is full at, and what the full state is doing.
        private int cap = ResourceHudMath.DefaultFoodCap;
        private bool reducedMotion;

        private IVisualElementScheduledItem tick;
        private double lastTickTime;

        public ResourceRing()
        {
            pickingMode = PickingMode.Ignore;

            // The class, not just Tokens.uss's :root, carries the
            // --resource-ring-* custom properties: they resolve reliably on
            // a selector matching this element, which is what
            // CustomStyleResolvedEvent actually reads.
            AddToClassList("hud__res-ring");

            style.position = Position.Absolute;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            style.left = 0;

            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
        }

        private void OnCustomStyleResolved(CustomStyleResolvedEvent evt)
        {
            ICustomStyle style = customStyle;
            skinThickness = style.TryGetValue(new CustomStyleProperty<float>("--res-thickness"), out float thickness)
                ? UiArtMath.Geometry(thickness, 8f, 1f, 40f) : 0f;

            ResourceRingColors.Read(style, ref colorCritical, ref colorLow, ref colorWarn,
                ref colorOk, ref colorGood, ref colorRich);
            ResourceRingColors.TryRead(style, "--ring-ghost", ref colorGhost);
            ResourceRingColors.TryRead(style, "--ring-pending", ref colorPending);

            MarkDirtyRepaint();
        }
        public void SetCap(int value)
        {
            if (value == cap) return;
            cap = value;
            UpdateFullState();
        }
        public void SetReducedMotion(bool value)
        {
            if (value == reducedMotion) return;
            reducedMotion = value;
            UpdateFullState();
        }

        private bool IsFullNow { get { return hasValue && ResourceHudMath.IsFull(currentValue, cap); } }

        private void UpdateFullState()
        {
            bool full = IsFullNow;

            if (full && !reducedMotion) StartTicking();
            MarkDirtyRepaint();
        }

        public void SetValue(int value, bool snap = false)
        {
            if (hasValue && value == currentValue) return;

            int previous = currentValue;
            bool wasFirst = !hasValue;

            currentValue = value;
            hasValue = true;

            if (snap || wasFirst)
            {
                StopTicking();
                shownValue = value;
                ghostValue = value;
                ghostFrom = value;
                fillSeconds = 0f;
                MarkDirtyRepaint();
                UpdateFullState();
                return;
            }

            if (value > previous)
            {
                // A gain sweeps from wherever the arc currently stands, which
                // may be mid-sweep already. An outstanding ghost is left alone:
                // the lit arc rises underneath it, and the white still showing
                // is the part of the spend not yet paid back.
                fillFrom = shownValue;
                fillElapsed = 0f;
                fillSeconds = ResourceRingMath.FillSeconds(value - fillFrom);
            }
            else
            {
                // A spend. The arc lands now; white is left where it was.
                // Whichever of the two stood higher is where the band starts,
                // so spending twice in a row cannot shorten the white.
                float from = shownValue > ghostValue ? shownValue : ghostValue;

                shownValue = value;
                fillSeconds = 0f;

                ghostFrom = from;
                ghostValue = from;
                ghostElapsed = 0f;
            }

            StartTicking();
            UpdateFullState();
        }

        // The player's in-flight production for this resource, nearest to
        // landing first - see ResourceProduction. Job 0 fills the segment
        // that will light next, job 1 the one after it, and so on.
        // Nothing is eased here. The fraction is the simulation's own timer
        // read through the tick alpha, so the fill moves at exactly the rate
        // the thing it reports moves at; inventing a curve on top would make
        // it lie about when the resource lands. A job that stops - the
        // villager moved, died, or a forge ran out of materials - simply
        // stops being reported and its white goes.
        public void SetProduction(float[] fractions, int count)
        {
            if (fractions == null) count = 0;
            if (count > production.Length) count = production.Length;
            if (count < 0) count = 0;

            bool changed = count != productionCount;
            for (int i = 0; i < count && !changed; i++) changed = production[i] != fractions[i];
            if (!changed) return;

            productionCount = count;
            for (int i = 0; i < count; i++) production[i] = fractions[i];

            MarkDirtyRepaint();
        }

        private void StartTicking()
        {
            lastTickTime = Time.unscaledTimeAsDouble;

            if (tick == null) tick = schedule.Execute(Tick).Every(TickMilliseconds);
            else tick.Resume();

            MarkDirtyRepaint();
        }

        private void StopTicking()
        {
            if (tick != null) tick.Pause();
        }

        private void Tick()
        {
            double now = Time.unscaledTimeAsDouble;
            float delta = (float)(now - lastTickTime);
            lastTickTime = now;
            if (delta <= 0f) return;

            bool moving = false;

            if (fillSeconds > 0f)
            {
                fillElapsed += delta;
                float t = fillElapsed / fillSeconds;

                if (t >= 1f)
                {
                    shownValue = currentValue;
                    fillSeconds = 0f;
                }
                else
                {
                    shownValue = fillFrom + (currentValue - fillFrom) * ResourceRingMath.FillEase(t);
                    moving = true;
                }
            }
            else if (shownValue != currentValue)
            {
                shownValue = currentValue;
            }

            if (ghostFrom > currentValue)
            {
                ghostElapsed += delta;
                float closed = ResourceRingMath.GhostFraction(ghostElapsed);

                if (closed >= 1f)
                {
                    ghostValue = currentValue;
                    ghostFrom = currentValue;
                }
                else
                {
                    ghostValue = ghostFrom + (currentValue - ghostFrom) * closed;
                    moving = true;
                }
            }
            else
            {
                ghostValue = currentValue;
            }

            // A full resource keeps the tick running for its pulse and wave.
            if (IsFullNow && !reducedMotion)
            {
                moving = true;
            }

            MarkDirtyRepaint();

            if (!moving) StopTicking();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect rect = contentRect;

            // Thickness grows with the width, so a larger semicircle has proportionally
            // larger rings rather than hairlines around a big hole.
            float thickness = skinThickness > 0f
                ? Mathf.Min(skinThickness, rect.width / 8f) : ResourceHudMath.RingThickness(rect.width);
            float ringGap = ResourceHudMath.RingGap(thickness);
            float step = thickness + ringGap;
            float minWidth = 2f * (ResourceRingMath.RingCount * thickness + (ResourceRingMath.RingCount - 1) * ringGap);
            if (rect.width <= minWidth) return;

            // Flat side down: the diameter runs along the host's bottom edge,
            // so the centre sits there too and every ring bulges upward from
            // it rather than surrounding a mid-box centre.
            Vector2 centre = new Vector2(rect.center.x, rect.yMax - thickness * 0.5f);
            float outerRadius = rect.width * 0.5f - thickness * 0.5f;

            Painter2D painter = context.painter2D;
            painter.lineWidth = thickness;
            painter.lineCap = LineCap.Butt;

            // The colour follows the real value, not the sweeping one, so a
            // gain across a stop boundary changes colour once on landing
            // rather than part-way through its own animation.
            Color baseColor = BaseColorFor(currentValue);

            // Full: every ring is mixed toward white, pulsing (steady under reduced motion),
            // and the wave crosses them together. waveProgress is -1 whenever it is resting.
            bool full = IsFullNow;
            float whiteMix = 0f;
            float waveProgress = -1f;
            if (full) ResourceHudMath.FullEffectAt(Time.unscaledTimeAsDouble, reducedMotion, out whiteMix, out waveProgress);

            for (int ring = 0; ring < ResourceRingMath.RingCount; ring++)
            {
                float radius = outerRadius - ring * step;
                Color lit = ShadeForRing(baseColor, ring);
                if (whiteMix > 0f) lit = Color.Lerp(lit, Color.white, whiteMix);
                DrawRing(painter, centre, radius, ring, lit, waveProgress);
            }
        }

        // One ring, segment by segment. Each segment draws up to three things
        // stacked in the same arc, and asking per segment rather than per ring
        // is what keeps the gaps between them unpainted by any of the three.
        //   THE LIT HEAD, in the resource's colour: what the player has.
        //   PRODUCTION, dim white: what is on its way, one job per segment,
        //     filling at the rate its timer is actually running at.
        //   THE SPEND GHOST, solid white: what just left.
        // The ghost goes on last, so where a spend covers a segment that is
        // also producing, the heavier white wins - and as the ghost closes it
        // uncovers the dimmer one underneath rather than hiding it for the
        // whole beat. Leaving is louder than arriving, which is the right way
        // round.
        private void DrawRing(Painter2D painter, Vector2 centre, float radius, int ring, Color litColor,
            float waveProgress)
        {
            float sweepPerSegment = ResourceRingMath.SweepDegrees / ResourceRingMath.SegmentsPerRing;
            float drawSweep = sweepPerSegment - SegmentGapDegrees;

            for (int i = 0; i < ResourceRingMath.SegmentsPerRing; i++)
            {
                float lit = ResourceRingMath.SegmentFraction(shownValue, ring, i);
                float ghost = ResourceRingMath.SegmentFraction(ghostValue, ring, i);
                float pending = PendingFor(ring, i);

                if (lit <= 0f && ghost <= 0f && pending <= 0f) continue;

                float start = ResourceRingMath.StartDegrees + i * sweepPerSegment + SegmentGapDegrees * 0.5f;

                if (lit > 0f) StrokeArc(painter, centre, radius, start, drawSweep, 0f, lit, litColor);
                if (pending > lit) StrokeArc(painter, centre, radius, start, drawSweep, lit, pending, colorPending);
                if (ghost > lit) StrokeArc(painter, centre, radius, start, drawSweep, lit, ghost, colorGhost);

                // The wave, over the lit part of a whole segment. Same alpha for the same
                // segment on every ring, so it crosses all three at once.
                if (waveProgress >= 0f && lit >= 1f)
                {
                    for (int slice = 0; slice < WaveSlices; slice++)
                    {
                        float alpha = ResourceHudMath.SliceWaveAlpha(i, ResourceRingMath.SegmentsPerRing,
                            slice, WaveSlices, waveProgress);
                        if (alpha <= 0f) continue;
                        StrokeArc(painter, centre, radius, start, drawSweep,
                            (float)slice / WaveSlices, (slice + 1f) / WaveSlices, new Color(1f, 1f, 1f, alpha));
                    }
                }
            }
        }

        // The in-flight job sitting on this segment, if there is one. Segments
        // are counted in whole units from zero, so the segment at unit
        // currentValue holds job 0 - the next one to land - and the queue runs
        // upward from there.
        private float PendingFor(int ring, int segment)
        {
            int job = ring * ResourceRingMath.SegmentsPerRing + segment - currentValue;
            if (job < 0 || job >= productionCount) return 0f;
            return production[job];
        }
        private static void StrokeArc(Painter2D painter, Vector2 centre, float radius,
            float segmentStart, float segmentSweep, float from, float to, Color color)
        {
            painter.strokeColor = color;
            painter.BeginPath();
            painter.Arc(centre, radius,
                segmentStart + segmentSweep * from,
                segmentStart + segmentSweep * to);
            painter.Stroke();
        }

        private Color BaseColorFor(int value)
        {
            return ResourceRingColors.BaseColorFor(value, colorCritical, colorLow, colorWarn,
                colorOk, colorGood, colorRich);
        }

        private static Color ShadeForRing(Color baseColor, int ring)
        {
            if (ring == 0) return baseColor;

            Color.RGBToHSV(baseColor, out float h, out float s, out float v);

            if (ring == 1)
            {
                s *= MiddleSaturationScale;
                v *= MiddleValueScale;
            }
            else
            {
                s *= InnerSaturationScale;
                v *= InnerValueScale;
            }

            Color shaded = Color.HSVToRGB(Mathf.Clamp01(h), Mathf.Clamp01(s), Mathf.Clamp01(v));
            shaded.a = baseColor.a;
            return shaded;
        }
    }
}
