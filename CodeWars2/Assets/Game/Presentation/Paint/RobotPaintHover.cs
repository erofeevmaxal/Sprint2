using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Presentation.Paint
{
    public sealed class RobotPaintHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public RectTransform Badge;
        public Text Label;

        private RectTransform viewport;
        private Camera arenaCamera;
        private Camera eventCamera;
        private World world;
        private EntityQuery robots;
        private bool hovered;

        private void Awake()
        {
            viewport = (RectTransform)transform;
            arenaCamera = Camera.main;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            eventCamera = eventData.enterEventCamera;
        }

        public void OnPointerExit(PointerEventData eventData) => Hide();

        private void LateUpdate()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (!hovered || Mouse.current == null || arenaCamera == null || current == null || !current.IsCreated)
            {
                Badge.gameObject.SetActive(false);
                return;
            }

            if (world != current)
            {
                DisposeQuery();
                world = current;
                robots = world.EntityManager.CreateEntityQuery(typeof(RobotIdentity), typeof(RobotPaint), typeof(LocalTransform));
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, Mouse.current.position.ReadValue(), eventCamera, out var point);
            var rect = viewport.rect;
            Vector3 location = arenaCamera.ViewportToWorldPoint(new Vector3(
                (point.x - rect.xMin) / rect.width, (point.y - rect.yMin) / rect.height, -arenaCamera.transform.position.z));

            var manager = world.EntityManager;
            using var entities = robots.ToEntityArray(Allocator.Temp);
            Entity selected = Entity.Null;
            float bestDistance = 0.75f * 0.75f;
            float3 position = default;
            foreach (var entity in entities)
            {
                var pose = manager.GetComponentData<LocalTransform>(entity);
                float distance = math.distancesq(pose.Position.xy, new float2(location.x, location.y));
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                selected = entity;
                position = pose.Position;
            }

            Badge.gameObject.SetActive(selected != Entity.Null);
            if (selected == Entity.Null) return;

            var paint = manager.GetComponentData<RobotPaint>(selected);
            Label.text = $"Краска  {Mathf.FloorToInt(paint.Amount)} / {Mathf.FloorToInt(paint.Capacity)}";
            var anchor = arenaCamera.WorldToViewportPoint(new Vector3(position.x, position.y + 0.9f, position.z));
            float halfWidth = Badge.rect.width * 0.5f;
            Badge.anchoredPosition = new Vector2(
                Mathf.Clamp(anchor.x * rect.width, halfWidth, rect.width - halfWidth),
                Mathf.Clamp(anchor.y * rect.height, 0, rect.height - Badge.rect.height));
        }

        private void Hide()
        {
            hovered = false;
            Badge.gameObject.SetActive(false);
        }

        private void OnDisable() => Hide();
        private void OnDestroy() => DisposeQuery();

        private void DisposeQuery()
        {
            if (world != null && world.IsCreated) robots.Dispose();
        }
    }
}
