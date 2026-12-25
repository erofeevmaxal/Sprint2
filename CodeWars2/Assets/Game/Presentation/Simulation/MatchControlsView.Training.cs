using Sprint2.Match;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private TrainingArena lessonArena;
        private float trainingTurnTravel;
        private GUIStyle rotationHint;

        public bool TrainingHoldingRobot => draggingRobot >= 0;
        public bool TrainingRotated { get; private set; }
        public Entity LastTrainingAssigned { get; private set; }
        public bool TrainingPriorityAssigned { get; private set; }

        public bool CourseProgramInUse => TrainingSession.Advanced && lessonArena.CourseProgramQualified;

        private bool TrainingCardAllowed(RobotKind kind) => TrainingSession.Advanced
            ? lessonArena.Shooter == Entity.Null && kind == TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Robot
            : TrainingSession.Stage switch
        {
            TrainingStage.PlaceRobot => kind == RobotKind.Common && lessonArena.Shooter == Entity.Null,
            TrainingStage.PushWall => kind == RobotKind.Push && lessonArena.Pusher == Entity.Null,
            _ => false
        };

        private static bool CourseNeedsRightFacing => TrainingSession.Advanced &&
            TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task is
                (CourseTask.TankShield or CourseTask.ScoutEnemy or CourseTask.SprayFan or CourseTask.TerritoryClock);

        private static bool ShowLessonSignals => TrainingSession.Advanced &&
            TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task is
                CourseTask.Signal or CourseTask.Send or CourseTask.Reinforcement;

        private static bool TurnLesson => TrainingSession.Advanced &&
            TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task == CourseTask.Turn;

        private static bool FacesRight(float heading) => Mathf.Abs(Mathf.DeltaAngle(heading, -90)) <= 23;

        private string TrainingPlacementError(ref int2 cell, ref float heading)
        {
            bool first = !TrainingSession.Advanced && TrainingSession.Stage == TrainingStage.PlaceRobot;
            var target = TrainingSession.Advanced || first ? TrainingArena.ShooterCell : TrainingArena.PusherCell;
            if (math.cmax(math.abs(cell - target)) > 1) return "Отпусти робота в отмеченной клетке.";

            cell = target;
            bool needsHeading = !TrainingSession.Advanced || CourseNeedsRightFacing;
            if ((first && trainingTurnTravel < 5) || (needsHeading && !FacesRight(heading)))
                return "Поверни стрелку вправо. Удерживай R или Q.";
            if (needsHeading) heading = -90;
            if (TurnLesson) heading = 180;
            return null;
        }

        private bool TrainingAssignmentTarget(Entity robot) => TrainingSession.Advanced ? robot == lessonArena.Shooter :
            TrainingSession.Stage == TrainingStage.PushWall ? robot == lessonArena.Pusher :
            robot == lessonArena.Shooter && TrainingSession.Stage is (TrainingStage.AssignRule or
                TrainingStage.Rescue or TrainingStage.DefeatRobot or TrainingStage.DestroyBase);

        private bool TrainingProgramAllowed(int slot) => TrainingSession.Advanced
            ? Editor.CanRunCourseDraft(slot)
            : TrainingSession.Stage switch
        {
            TrainingStage.AssignRule or TrainingStage.PushWall => slot == 0 && Editor.HasTrainingShot,
            TrainingStage.Rescue => slot == 1 && Editor.HasTrainingRescue,
            TrainingStage.DefeatRobot or TrainingStage.DestroyBase => slot == 0 && Editor.HasTrainingPriority,
            _ => false
        };

        // Show the gesture only for the first card and the first program. The field marker
        // stays at the destination while this short trail identifies what to pick up.
        private void DrawTrainingDragGuide(Rect source, Vector2 destination, Rect field)
        {
            if (draggingRobot >= 0 || draggingProgram >= 0 || TrainingHud.InputHeld || !field.Contains(destination)) return;
            Vector2 towards = destination - source.center;
            var direction = towards.normalized;
            float edge = Mathf.Min(source.width / Mathf.Max(0.01f, Mathf.Abs(direction.x)),
                source.height / Mathf.Max(0.01f, Mathf.Abs(direction.y))) * 0.5f;
            float length = Mathf.Min(76 * matchCanvas.scaleFactor, towards.magnitude - edge - 12);
            if (length < 16) return;

            var origin = source.center + direction * edge;
            var dot = Mathf.Clamp(source.height / 12, 3, 7);
            float motion = Mathf.Repeat(Time.unscaledTime * 0.55f, 1);
            for (int i = 0; i < 5; i++)
            {
                float t = (i + motion) / 5;
                var point = origin + direction * (length * t);
                var screen = new Vector2(point.x, Screen.height - point.y);
                if (TrainingHud.Covers(screen) || Editor.Covers(screen)) continue;
                var tint = Accepted;
                tint.a = 0.8f * Mathf.Sin(t * Mathf.PI);
                Plate(new Rect(point.x - dot / 2, point.y - dot / 2, dot, dot), tint, dot / 2);
            }
        }

        private void DrawRotationHint()
        {
            rotationHint ??= new GUIStyle(PriceLabel) { fontSize = 12, richText = false };
            string label = "Q  ↶       ↷  R";
            if (TurnLesson) label = "Робот смотрит вверх";
            else if (CourseNeedsRightFacing || TrainingSession.Guided && !TrainingSession.Advanced)
                label = FacesRight(robotDragClockwiseDegrees) ? "Направление верное" : "Поверни вправо клавишей R";
            var message = new GUIContent(label);
            float width = rotationHint.CalcSize(message).x + 16;
            var rect = new Rect(Mathf.Clamp(pointer.x - width / 2, 4, Mathf.Max(4, Screen.width - width - 4)),
                Mathf.Clamp(pointer.y + 47, 4, Screen.height - 24), width, 21);
            Plate(rect, Navy, 6);
            GUI.Label(rect, message, rotationHint);
        }
    }
}
