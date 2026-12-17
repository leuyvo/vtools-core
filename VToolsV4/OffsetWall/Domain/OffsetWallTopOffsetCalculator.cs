// Project: vtools-core
// Component: Offset Wall
// Purpose: Calculates target wall top offsets and values to apply from structural reference geometry.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Linq;
using VToolsV4.OffsetWall.Models;

namespace VToolsV4.OffsetWall.Domain
{
    internal static class OffsetWallTopOffsetCalculator
    {
        internal static (Result? Wall, Result? Frame) Calculate(
            List<double> floorOffsets,
            List<double> frameOffsets,
            double currentTopOffset,
            double additionMillimeters,
            OffsetWallCalculationMode mode)
        {
            List<double> candidates = [];
            if (floorOffsets.Count > 0)
            {
                candidates.Add(floorOffsets.Max());
            }

            Result? frame = null;
            if (frameOffsets.Count > 0)
            {
                double frameOffset = frameOffsets.Max();
                frame = CalculateOffset(frameOffset, currentTopOffset, additionMillimeters, mode);
                candidates.Add(frameOffset);
            }

            Result? wall = candidates.Count > 0
                ? CalculateOffset(candidates.Max(), currentTopOffset, additionMillimeters, mode)
                : null;
            return (wall, frame);
        }

        internal static double ValueToApply(
            double currentTopOffset,
            double targetTopOffset,
            double topOffsetDelta,
            OffsetWallApplyMode mode)
        {
            return mode == OffsetWallApplyMode.AddToExisting
                ? currentTopOffset + topOffsetDelta
                : targetTopOffset;
        }

        private static Result CalculateOffset(
            double offset,
            double currentTopOffset,
            double additionMillimeters,
            OffsetWallCalculationMode mode)
        {
            if (mode == OffsetWallCalculationMode.Smart)
            {
                double roundedMillimeters = Math.Round(
                    offset * OffsetWallConstants.MillimetersPerFoot - additionMillimeters,
                    0);
                double target = -(roundedMillimeters / OffsetWallConstants.MillimetersPerFoot);
                return new Result(offset, target, target - currentTopOffset);
            }

            double delta = offset + additionMillimeters / OffsetWallConstants.MillimetersPerFoot;
            return new Result(delta, currentTopOffset + delta, delta);
        }

        internal readonly struct Result(double distance, double target, double delta)
        {
            internal double Distance { get; } = distance;
            internal double Target { get; } = target;
            internal double Delta { get; } = delta;
            internal bool HasOffset => Math.Abs(Delta) > OffsetWallConstants.GeometryTolerance;
        }
    }
}
