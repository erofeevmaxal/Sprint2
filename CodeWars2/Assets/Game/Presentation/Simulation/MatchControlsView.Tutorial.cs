using Sprint2.Match;
using Sprint2.Affiliation;
using Sprint2.WorldObjects;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private RectTransform tutorialPanel;
        private RectTransform tutorialOpener;
        private int suppressDeploymentThroughFrame = -1;

        public void ConfigureTutorialInput(RectTransform panel, RectTransform opener)
        {
            tutorialPanel = panel;
            tutorialOpener = opener;
        }

        public void CancelDeploymentDrag()
        {
            draggingRobot = draggingProgram = -1;
            draggedXml = null;
            pointerDown = pointerUp = false;
            suppressDeploymentThroughFrame = Time.frameCount;
        }

        private bool TutorialBlocksPointer(Vector2 guiPoint)
        {
            if (Time.frameCount <= suppressDeploymentThroughFrame) return true;
            var screenPoint = new Vector2(guiPoint.x, Screen.height - guiPoint.y);
            var camera = matchCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : matchCanvas.worldCamera;
            return Contains(tutorialPanel, screenPoint, camera) || Contains(tutorialOpener, screenPoint, camera);
        }

        private static bool Contains(RectTransform rect, Vector2 point, Camera camera) =>
            rect != null && rect.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(rect, point, camera);

        public bool TryGetTutorialHandBounds(out Rect screenBounds)
        {
            screenBounds = default;
            if (arenaViewport == null || matchCanvas == null || !arenaViewport.gameObject.activeInHierarchy
                || !Connect() || !matchQuery.GetSingleton<MatchState>().Running) return false;

            int count = world.EntityManager.GetBuffer<RobotRosterEntry>(matchQuery.GetSingletonEntity(), true).Length;
            if (count == 0) return false;
            var hand = HandBounds(ScreenRect(arenaViewport), count);
            var firstCard = HandCard(hand, 0, count);
            screenBounds = new Rect(firstCard.x, Screen.height - firstCard.yMax, firstCard.width, firstCard.height);
            return true;
        }

        public bool TryGetTutorialBaseBounds(out Rect screenBounds)
        {
            screenBounds = default;
            var camera = Camera.main;
            if (camera == null || arenaViewport == null || matchCanvas == null
                || !arenaViewport.gameObject.activeInHierarchy || !Connect()) return false;

            var manager = world.EntityManager;
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            var enemy = player == 0 ? AffiliationColor.Red : AffiliationColor.Blue;
            using var query = manager.CreateEntityQuery(typeof(WorldObject), typeof(ColorAffiliation), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                if (manager.GetComponentData<WorldObject>(entity).Building != BuildingKind.Base
                    || manager.GetComponentData<ColorAffiliation>(entity).Color != enemy) continue;

                var pose = manager.GetComponentData<LocalTransform>(entity);
                var center = new Vector3(pose.Position.x, pose.Position.y, pose.Position.z);
                var extent = new Vector3(1.1f, 1.1f, 0) * pose.Scale;
                var minimum = camera.WorldToViewportPoint(center - extent);
                var maximum = camera.WorldToViewportPoint(center + extent);
                if (minimum.z <= 0 || maximum.x < 0 || maximum.y < 0 || minimum.x > 1 || minimum.y > 1)
                    return false;

                var arena = ScreenRect(arenaViewport);
                float bottom = Screen.height - arena.yMax;
                screenBounds = Rect.MinMaxRect(
                    arena.x + Mathf.Clamp01(minimum.x) * arena.width,
                    bottom + Mathf.Clamp01(minimum.y) * arena.height,
                    arena.x + Mathf.Clamp01(maximum.x) * arena.width,
                    bottom + Mathf.Clamp01(maximum.y) * arena.height);
                return true;
            }
            return false;
        }
    }
}
