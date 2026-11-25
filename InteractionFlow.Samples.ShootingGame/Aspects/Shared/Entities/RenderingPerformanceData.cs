using System;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public sealed class RenderingPerformanceData
    {
        private readonly Lock gate = new();
        private ProfileMode profileMode = ProfileMode.Frame;
        private TimeSpan BeginDrawingTime { get; set; }
        private TimeSpan StorageReadTime { get; set; }
        private TimeSpan DrawDataBuildTime { get; set; }
        private TimeSpan DrawingTime { get; set; }
        private TimeSpan EndDrawingTime { get; set; }
        private TimeSpan SampledLookupTime { get; set; }
        private TimeSpan SampledShapeMatrixTime { get; set; }
        private TimeSpan SampledGeometryTime { get; set; }
        private TimeSpan SampledSubmissionTime { get; set; }
        private TimeSpan SampledBlendTime { get; set; }
        private long Commands { get; set; }
        private long SampledCommands { get; set; }
        private long FillCalls { get; set; }
        private long LineCalls { get; set; }
        private long BlendCalls { get; set; }
        private long Frames { get; set; }
        private TimeSpan SampledEdgeTime { get; set; }
        private TimeSpan SampledFillTime { get; set; }
        private TimeSpan SampledLineTime { get; set; }
        private long SampledEdges { get; set; }
        private long SampledFillCalls { get; set; }
        private long SampledLineCalls { get; set; }

        public enum ProfileMode { Off, Frame, SampledShapes, SampledCalls, AllShapes }

        // CPU wall time. EndDrawing also includes buffer submission, presentation and FPS waiting.
        // Sampled times are sums for sampled commands only, not estimates of full-frame costs.
        public readonly record struct Snapshot
        {
            public TimeSpan BeginDrawingTime { get; init; }
            public TimeSpan StorageReadTime { get; init; }
            public TimeSpan DrawDataBuildTime { get; init; }
            public TimeSpan DrawingTime { get; init; }
            public TimeSpan EndDrawingTime { get; init; }
            public TimeSpan SampledLookupTime { get; init; }
            public TimeSpan SampledShapeMatrixTime { get; init; }
            public TimeSpan SampledGeometryTime { get; init; }
            public TimeSpan SampledSubmissionTime { get; init; }
            public TimeSpan SampledBlendTime { get; init; }
            public long Commands { get; init; }
            public long SampledCommands { get; init; }
            public long FillCalls { get; init; }
            public long LineCalls { get; init; }
            public long BlendCalls { get; init; }
            public long Frames { get; init; }
            public TimeSpan SampledEdgeTime { get; init; }
            public TimeSpan SampledFillTime { get; init; }
            public TimeSpan SampledLineTime { get; init; }
            public long SampledEdges { get; init; }
            public long SampledFillCalls { get; init; }
            public long SampledLineCalls { get; init; }

            public Snapshot Add(Snapshot other) => new()
            {
                BeginDrawingTime = BeginDrawingTime + other.BeginDrawingTime,
                StorageReadTime = StorageReadTime + other.StorageReadTime,
                DrawDataBuildTime = DrawDataBuildTime + other.DrawDataBuildTime,
                DrawingTime = DrawingTime + other.DrawingTime,
                EndDrawingTime = EndDrawingTime + other.EndDrawingTime,
                SampledLookupTime = SampledLookupTime + other.SampledLookupTime,
                SampledShapeMatrixTime = SampledShapeMatrixTime + other.SampledShapeMatrixTime,
                SampledGeometryTime = SampledGeometryTime + other.SampledGeometryTime,
                SampledSubmissionTime = SampledSubmissionTime + other.SampledSubmissionTime,
                SampledBlendTime = SampledBlendTime + other.SampledBlendTime,
                Commands = Commands + other.Commands,
                SampledCommands = SampledCommands + other.SampledCommands,
                FillCalls = FillCalls + other.FillCalls,
                LineCalls = LineCalls + other.LineCalls,
                BlendCalls = BlendCalls + other.BlendCalls,
                Frames = Frames + other.Frames,
                SampledEdgeTime = SampledEdgeTime + other.SampledEdgeTime,
                SampledFillTime = SampledFillTime + other.SampledFillTime,
                SampledLineTime = SampledLineTime + other.SampledLineTime,
                SampledEdges = SampledEdges + other.SampledEdges,
                SampledFillCalls = SampledFillCalls + other.SampledFillCalls,
                SampledLineCalls = SampledLineCalls + other.SampledLineCalls
            };
        }

        public ProfileMode GetProfileMode()
        {
            lock (gate)
                return profileMode;
        }

        public void SetProfileMode(ProfileMode mode)
        {
            lock (gate)
            {
                profileMode = mode;
                CopyMeasurements(default);
            }
        }

        public Snapshot GetSnapshot()
        {
            lock (gate)
                return new Snapshot
                {
                    BeginDrawingTime = BeginDrawingTime,
                    StorageReadTime = StorageReadTime,
                    DrawDataBuildTime = DrawDataBuildTime,
                    DrawingTime = DrawingTime,
                    EndDrawingTime = EndDrawingTime,
                    SampledLookupTime = SampledLookupTime,
                    SampledShapeMatrixTime = SampledShapeMatrixTime,
                    SampledGeometryTime = SampledGeometryTime,
                    SampledSubmissionTime = SampledSubmissionTime,
                    SampledBlendTime = SampledBlendTime,
                    Commands = Commands,
                    SampledCommands = SampledCommands,
                    FillCalls = FillCalls,
                    LineCalls = LineCalls,
                    BlendCalls = BlendCalls,
                    Frames = Frames,
                    SampledEdgeTime = SampledEdgeTime,
                    SampledFillTime = SampledFillTime,
                    SampledLineTime = SampledLineTime,
                    SampledEdges = SampledEdges,
                    SampledFillCalls = SampledFillCalls,
                    SampledLineCalls = SampledLineCalls
                };
        }

        public void SetMeasurements(in Snapshot measurements)
        {
            lock (gate)
                CopyMeasurements(in measurements);
        }

        // The caller holds gate while all mutable properties are replaced together.
        private void CopyMeasurements(in Snapshot measurements)
        {
            BeginDrawingTime = measurements.BeginDrawingTime;
            StorageReadTime = measurements.StorageReadTime;
            DrawDataBuildTime = measurements.DrawDataBuildTime;
            DrawingTime = measurements.DrawingTime;
            EndDrawingTime = measurements.EndDrawingTime;
            SampledLookupTime = measurements.SampledLookupTime;
            SampledShapeMatrixTime = measurements.SampledShapeMatrixTime;
            SampledGeometryTime = measurements.SampledGeometryTime;
            SampledSubmissionTime = measurements.SampledSubmissionTime;
            SampledBlendTime = measurements.SampledBlendTime;
            Commands = measurements.Commands;
            SampledCommands = measurements.SampledCommands;
            FillCalls = measurements.FillCalls;
            LineCalls = measurements.LineCalls;
            BlendCalls = measurements.BlendCalls;
            Frames = measurements.Frames;
            SampledEdgeTime = measurements.SampledEdgeTime;
            SampledFillTime = measurements.SampledFillTime;
            SampledLineTime = measurements.SampledLineTime;
            SampledEdges = measurements.SampledEdges;
            SampledFillCalls = measurements.SampledFillCalls;
            SampledLineCalls = measurements.SampledLineCalls;
        }
    }
}
