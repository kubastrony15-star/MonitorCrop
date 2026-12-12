// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.Linq;

namespace MonitorCrop
{
    internal struct Margins
    {
        internal readonly int Left, Top, Right, Bottom;

        internal Margins(int left, int top, int right, int bottom)
        {
            if (left < 0 || top < 0 || right < 0 || bottom < 0) throw new ArgumentOutOfRangeException("margins", Ui.T("Margins cannot be negative.", "Marginesy muszą być nieujemne."));
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        internal RectL Region(SizeU panel)
        {
            if ((long)Left + Right >= panel.Width || (long)Top + Bottom >= panel.Height)
                throw new ArgumentException(Ui.T("Leave at least one pixel on each axis.", "Marginesy muszą zostawić co najmniej jeden piksel obrazu w obu osiach."));
            return new RectL(Left, Top, checked((int)panel.Width - Right), checked((int)panel.Height - Bottom));
        }

        public override string ToString() { return string.Format("L={0}, T={1}, R={2}, B={3}", Left, Top, Right, Bottom); }
    }

    internal sealed class CropPlan
    {
        internal readonly DisplayConfiguration Original, Candidate;
        internal readonly Monitor Monitor;
        internal readonly Margins Margins;
        internal readonly RectL Region;

        private CropPlan(DisplayConfiguration original, DisplayConfiguration candidate, Monitor monitor, Margins margins, RectL region)
        {
            Original = original;
            Candidate = candidate;
            Monitor = monitor;
            Margins = margins;
            Region = region;
        }

        internal static CropPlan Create(DisplayConfiguration config, Monitor monitor, Margins margins)
        {
            int index = monitor.Index;
            DisplayPath selected = CheckSelected(config, index);
            SizeU panel = config.SignalAt(index).Value.ActiveSize;
            RectL region = margins.Region(panel);
            var paths = (DisplayPath[])config.Paths.Clone();
            var modes = (DisplayMode[])config.Modes.Clone();
            SourceMode source = modes[selected.SourceIndex].Data.Source;
            source.Position = FindPosition(source.Position, region.Width, region.Height, OtherBounds(config, index));
            source.Width = (uint)region.Width;
            source.Height = (uint)region.Height;
            modes[selected.SourceIndex].Data.Source = source;
            modes[selected.ImageIndex].Data.Image = new DesktopImage
            {
                PathSourceSize = new PointL(checked((int)panel.Width), checked((int)panel.Height)),
                DesktopImageRegion = region,
                DesktopImageClip = new RectL(0, 0, region.Width, region.Height)
            };
            // The virtual source surface and the target have the same size.
            paths[index].Target.Scaling = Scaling.Identity;
            return new CropPlan(config, new DisplayConfiguration(paths, modes), monitor, margins, region);
        }

        internal static DisplayConfiguration RestoreMonitor(DisplayConfiguration current, int index, DisplayConfiguration saved, int savedIndex)
        {
            DisplayPath path = CheckSelected(current, index);
            DisplayPath originalPath = CheckSelected(saved, savedIndex);
            var paths = (DisplayPath[])current.Paths.Clone();
            var modes = (DisplayMode[])current.Modes.Clone();
            SourceMode source = saved.SourceAt(savedIndex).Value;
            PointL currentPosition = current.SourceAt(index).Value.Position;
            List<RectL> others = OtherBounds(current, index);
            int width = checked((int)source.Width);
            int height = checked((int)source.Height);
            bool primary = currentPosition.Equals(new PointL());
            if (primary != source.Position.Equals(new PointL()) || !Fits(source.Position, width, height, others))
                source.Position = FindPosition(currentPosition, width, height, others);
            modes[path.SourceIndex].Data.Source = source;
            modes[path.ImageIndex].Data.Image = saved.ImageAt(savedIndex).Value;
            modes[path.TargetIndex].Data.Signal = saved.SignalAt(savedIndex).Value;
            paths[index].Target.Scaling = originalPath.Target.Scaling;
            paths[index].Target.RefreshRate = originalPath.Target.RefreshRate;
            paths[index].Target.ScanLineOrdering = originalPath.Target.ScanLineOrdering;
            // Preserve the saved refresh policy for this path, while retaining the current topology flags.
            const uint boostRefreshRate = 0x10;
            paths[index].Flags = (path.Flags & ~boostRefreshRate) | (originalPath.Flags & boostRefreshRate);
            return new DisplayConfiguration(paths, modes);
        }

        private static DisplayPath CheckSelected(DisplayConfiguration config, int index)
        {
            config.CheckComplete();
            DisplayPath selected = config.Paths[index];
            if (!selected.SupportsVirtual || !config.ImageAt(index).HasValue)
                throw new InvalidOperationException(Ui.T("This path does not expose a virtual desktop image.", "Ścieżka monitora nie udostępnia trybu wirtualnego z informacją o obrazie pulpitu."));
            if (selected.Target.Rotation != Rotation.Identity)
                throw new InvalidOperationException(Ui.T("Only unrotated displays are supported.", "Przycinanie wymaga orientacji poziomej bez obrotu."));
            for (int i = 0; i < config.Paths.Length; i++)
            {
                if (i == index) continue;
                DisplayPath other = config.Paths[i];
                if (other.SourceIndex == selected.SourceIndex || (other.Source.Adapter.Equals(selected.Source.Adapter) && other.Source.Id == selected.Source.Id) ||
                    (other.SupportsVirtual && other.ImageIndex == selected.ImageIndex))
                    throw new InvalidOperationException(Ui.T("This display shares a source. Switch to Extend in Windows first.", "Wybrany monitor współdzieli tryb z innym ekranem. Przycinanie wymaga osobnego źródła w trybie Rozszerz."));
            }
            return selected;
        }

        private static List<RectL> OtherBounds(DisplayConfiguration config, int index)
        {
            return Enumerable.Range(0, config.Paths.Length).Where(i => i != index)
                .Select(i => config.SourceAt(i).Value.Bounds).Distinct().ToList();
        }

        // Validation is exact. A nearby size might expose a damaged edge.
        internal static CropPlan Validate(DisplayConfiguration config, Monitor selected, Margins requested, Action<string> log)
        {
            CropPlan plan = Create(config, selected, requested);
            DisplayConfiguration.Check(config.Set(SetFlags.Validate, log), "SDC_VALIDATE (original)");
            log(string.Format("SDC_VALIDATE {0} × {1}, {2}", plan.Region.Width, plan.Region.Height, requested));
            DisplayConfiguration.Check(plan.Candidate.Set(SetFlags.Validate, log), "SDC_VALIDATE");
            return plan;
        }

        private static PointL FindPosition(PointL origin, int width, int height, List<RectL> others)
        {
            if (Fits(origin, width, height, others)) return origin;
            if (origin.X == 0 && origin.Y == 0) throw PlacementError();

            var xs = new HashSet<int> { origin.X };
            var ys = new HashSet<int> { origin.Y };
            foreach (RectL rect in others)
            {
                AddPositions(xs, rect.Left, rect.Right, width);
                AddPositions(ys, rect.Top, rect.Bottom, height);
            }
            var positions = from x in xs from y in ys
                orderby Math.Abs((long)x - origin.X) + Math.Abs((long)y - origin.Y), x, y
                select new PointL(x, y);
            foreach (PointL point in positions)
                if ((point.X != 0 || point.Y != 0) && Fits(point, width, height, others)) return point;
            throw PlacementError();
        }

        private static void AddPositions(HashSet<int> positions, int start, int end, int length)
        {
            positions.Add(start - length);
            positions.Add(start - length + 1);
            positions.Add(end - 1);
            positions.Add(end);
        }

        private static InvalidOperationException PlacementError()
        {
            return new InvalidOperationException(Ui.T("The crop would separate desktops. Rearrange the displays in Windows first.", "Po przycięciu nie ma spójnego układu pulpitu przy bieżących pozycjach pozostałych ekranów."));
        }

        private static bool Fits(PointL origin, int width, int height, List<RectL> others)
        {
            var proposed = new RectL(origin.X, origin.Y, checked(origin.X + width), checked(origin.Y + height));
            if (others.Any(other => HorizontalOverlap(proposed, other) && VerticalOverlap(proposed, other))) return false;
            var reached = new List<RectL> { proposed };
            var remaining = new List<RectL>(others);
            for (int i = 0; i < reached.Count; i++)
            {
                RectL edge = reached[i];
                for (int j = remaining.Count - 1; j >= 0; j--)
                {
                    RectL next = remaining[j];
                    if ((HorizontalOverlap(edge, next) && (edge.Bottom == next.Top || next.Bottom == edge.Top)) ||
                        (VerticalOverlap(edge, next) && (edge.Right == next.Left || next.Right == edge.Left)))
                    {
                        reached.Add(next);
                        remaining.RemoveAt(j);
                    }
                }
            }
            return remaining.Count == 0;
        }

        private static bool HorizontalOverlap(RectL a, RectL b) { return a.Left < b.Right && b.Left < a.Right; }
        private static bool VerticalOverlap(RectL a, RectL b) { return a.Top < b.Bottom && b.Top < a.Bottom; }
    }
}
