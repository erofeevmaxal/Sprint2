using Sprint2.Arena.Cells;
using Sprint2.Match;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private void LateUpdate()
        {
            Vector3 point = default;
            string label = "";
            bool visible = prepared && !navigating && TryTarget(out point, out label);
            if (visible)
            {
                var cameraPoint = arenaCamera.WorldToViewportPoint(point);
                var viewport = (RectTransform)Viewport.transform;
                Vector3 onCanvas = viewport.TransformPoint(viewport.rect.min +
                    Vector2.Scale(new Vector2(cameraPoint.x, cameraPoint.y), viewport.rect.size));
                if (TrainingSession.Practice)
                    visible = PlacePracticeMarker(viewport, cameraPoint, ref onCanvas, ref label);
                else
                    visible = cameraPoint.z > 0 && cameraPoint.x > 0.04f && cameraPoint.x < 0.96f &&
                        cameraPoint.y > 0.1f && cameraPoint.y < 0.84f;
                if (visible)
                {
                    Target.position = onCanvas;
                    if (TargetName.text != label) TargetName.text = label;
                    float size = Mathf.Clamp(viewport.rect.height / (2 * arenaCamera.orthographicSize), 22, 60);
                    Target.sizeDelta = new Vector2(size, size);
                }
            }
            if (Target.gameObject.activeSelf != visible) Target.gameObject.SetActive(visible);
        }

        private bool TryTarget(out Vector3 point, out string label)
        {
            point = default;
            label = "";
            if (arenaCamera == null || world == null || !world.IsCreated) return false;
            if (TrainingSession.Practice) return PracticeTarget(out point, out label);
            if (TrainingSession.Advanced) return CourseTarget(out point, out label);
            switch (TrainingSession.Stage)
            {
                case TrainingStage.PlaceRobot:
                    point = CellCenter(TrainingArena.ShooterCell);
                    label = "Обычный";
                    return true;
                case TrainingStage.AssignRule:
                    label = "Сюда программу";
                    return Position(arena.Shooter, out point);
                case TrainingStage.PaintWall:
                    label = "Подвижная стена";
                    return Position(arena.Wall, out point);
                case TrainingStage.PushWall:
                    if (arena.Pusher != Entity.Null)
                    {
                        label = Controls.LastTrainingAssigned == arena.Pusher ? "Стена" : "Толкатель";
                        return Position(Controls.LastTrainingAssigned == arena.Pusher ? arena.Wall : arena.Pusher, out point);
                    }
                    point = CellCenter(TrainingArena.PusherCell);
                    label = "Толкатель";
                    return true;
                case TrainingStage.Rescue:
                    if (!RescueEditorReady || (Controls.Editor.HasTrainingRescue && Controls.LastTrainingAssigned != arena.Shooter))
                    {
                        label = RescueEditorReady ? "Сюда программу" : "Чужая краска";
                        return Position(arena.Shooter, out point);
                    }
                    point = CellCenter(TrainingArena.SafeCell);
                    label = "Укрытие";
                    return true;
                case TrainingStage.DefeatRobot:
                    if (Controls.Editor.HasTrainingPriority && !Controls.TrainingPriorityAssigned)
                    {
                        label = "Сюда программу";
                        return Position(arena.Shooter, out point);
                    }
                    label = "Красный робот";
                    return Position(arena.Enemy, out point);
                case TrainingStage.DestroyBase:
                    if (TrainingSession.EntryStage == TrainingStage.DestroyBase && Controls.LastTrainingAssigned != arena.Shooter)
                    {
                        label = "Сюда программу";
                        return Position(arena.Shooter, out point);
                    }
                    label = "Красная база";
                    return Position(arena.Base, out point);
                default: return false;
            }
        }

        private bool Position(Entity entity, out Vector3 point)
        {
            point = default;
            var manager = world.EntityManager;
            if (entity == Entity.Null || !manager.HasComponent<LocalTransform>(entity)) return false;
            var pose = manager.GetComponentData<LocalTransform>(entity).Position;
            point = new Vector3(pose.x, pose.y, 0);
            return true;
        }

        private static Vector2 CellCenter(Unity.Mathematics.int2 cell) => (Vector2)CellCoordinates.Center(cell);

        private void FrameArena()
        {
            if (!prepared || Viewport == null) return;
            var from = (Vector3)CellCenter(TrainingArena.ShooterCell);
            if (Position(arena.Shooter, out var robot)) from = robot;
            if (TrainingSession.Advanced) { FrameCourse(from); return; }
            var to = (Vector3)CellCenter(TrainingArena.PusherCell);
            if (TrainingSession.Stage == TrainingStage.Rescue)
                to = CellCenter(TrainingArena.SafeCell);
            else if ((int)TrainingSession.Stage >= (int)TrainingStage.DefeatRobot && Position(arena.Base, out var targetBase))
                to = targetBase;
            else if (Position(arena.Wall, out var wall)) to = wall;

            var center = (from + to) * 0.5f;
            Viewport.FrameTrainingArea(center, Mathf.Max(8, Mathf.Abs(from.x - to.x) * 0.5f + 4),
                Mathf.Max(5.5f, Mathf.Abs(from.y - to.y) * 0.5f + 4));
        }
    }
}
