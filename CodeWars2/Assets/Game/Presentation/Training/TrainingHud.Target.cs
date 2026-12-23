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
                    if (!string.IsNullOrEmpty(label) && TargetName.text != label) TargetName.text = label;
                    float size = Mathf.Clamp(viewport.rect.height / (2 * arenaCamera.orthographicSize), 22, 60);
                    Target.sizeDelta = new Vector2(size, size);
                    if (TrainingSession.Guided)
                    {
                        var tag = TargetName.transform.parent.gameObject;
                        bool caption = !string.IsNullOrEmpty(label);
                        if (tag.activeSelf != caption) tag.SetActive(caption);
                        if (caption) PlaceCaption(viewport, onCanvas, size);
                    }
                }
            }
            if (Target.gameObject.activeSelf != visible) Target.gameObject.SetActive(visible);
        }

        // Keep the bracket on the exact cell. Only the caption moves near the hand or an edge.
        private void PlaceCaption(RectTransform viewport, Vector3 position, float size)
        {
            var tag = (RectTransform)TargetName.transform.parent;
            var local = viewport.InverseTransformPoint(position);
            var area = viewport.rect;
            float width = Mathf.Clamp(TargetName.preferredWidth + 18, 68, 168);
            tag.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            float margin = width / 2 + 6;
            float x = Mathf.Clamp(local.x, area.xMin + margin, area.xMax - margin) - local.x;
            bool above = local.y - size / 2 - tag.rect.height < area.yMin + 84;
            tag.anchorMin = tag.anchorMax = new Vector2(0.5f, above ? 1 : 0);
            tag.pivot = new Vector2(0.5f, above ? 0 : 1);
            tag.anchoredPosition = new Vector2(x, above ? 5 : -5);
        }

        private bool TryTarget(out Vector3 point, out string label)
        {
            point = default;
            label = "";
            if (arenaCamera == null || world == null || !world.IsCreated) return false;
            if (TrainingSession.Practice) return PracticeTarget(out point, out label);
            if (TrainingSession.Advanced) return CourseTarget(out point, out label);
            if (observation == Observation.Foundation) return false;
            switch (TrainingSession.Stage)
            {
                case TrainingStage.PlaceRobot:
                    point = CellCenter(TrainingArena.ShooterCell);
                    return true;
                case TrainingStage.AssignRule:
                    return Position(arena.Shooter, out point);
                case TrainingStage.PaintWall:
                    return Position(arena.Wall, out point);
                case TrainingStage.PushWall:
                    if (arena.Pusher != Entity.Null)
                        return Controls.LastTrainingAssigned != arena.Pusher && Position(arena.Pusher, out point);
                    point = CellCenter(TrainingArena.PusherCell);
                    return true;
                case TrainingStage.Rescue:
                    if (!RescueEditorReady || (Controls.Editor.HasTrainingRescue && Controls.LastTrainingAssigned != arena.Shooter))
                        return Position(arena.Shooter, out point);
                    point = CellCenter(TrainingArena.SafeCell);
                    return true;
                case TrainingStage.DefeatRobot:
                    if (Controls.Editor.HasTrainingPriority && !Controls.TrainingPriorityAssigned)
                        return Position(arena.Shooter, out point);
                    return Position(arena.Enemy, out point);
                case TrainingStage.DestroyBase:
                    if (TrainingSession.EntryStage == TrainingStage.DestroyBase && Controls.LastTrainingAssigned != arena.Shooter)
                        return Position(arena.Shooter, out point);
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

        private void FrameArena(bool smooth = false)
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
            float width = Mathf.Max(8, Mathf.Abs(from.x - to.x) * 0.5f + 4);
            float height = Mathf.Max(5.5f, Mathf.Abs(from.y - to.y) * 0.5f + 4);
            if (smooth && Application.isPlaying && arenaCamera != null)
                StartCoroutine(PanTo(center, width, height));
            else Viewport.FrameTrainingArea(center, width, height);
        }

        private System.Collections.IEnumerator PanTo(Vector2 center, float width, float height)
        {
            const float duration = 0.6f;
            var start = (Vector2)arenaCamera.transform.position;
            float size = arenaCamera.orthographicSize;
            float aspect = arenaCamera.aspect;
            float endSize = Mathf.Max(height, width / aspect);
            float elapsed = 0;
            while (elapsed < duration)
            {
                yield return null;
                if (navigating) continue;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0, 1, elapsed / duration);
                float zoom = Mathf.Lerp(size, endSize, t);
                Viewport.FrameTrainingArea(Vector2.Lerp(start, center, t), zoom * aspect, zoom);
            }
        }
    }
}
