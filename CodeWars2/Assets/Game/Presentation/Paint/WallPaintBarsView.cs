using System.Collections.Generic;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Sprint2.Presentation.Paint
{
    public sealed class WallPaintBarsView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public WallPaintBarsGraphic Graphic;
        [Min(0)] public float ChangeDuration = 2;
        [Min(0.01f)] public float FadeDuration = 0.2f;
        public float VerticalOffset = 10;

        private readonly Dictionary<Entity, WallPaintBarState> bars = new Dictionary<Entity, WallPaintBarState>();
        private readonly HashSet<Entity> removed = new HashSet<Entity>();
        private RectTransform viewport;
        private Camera arenaCamera;
        private Camera eventCamera;
        private World world;
        private EntityQuery walls;
        private bool hovered;

        private void Awake()
        {
            viewport = (RectTransform)transform;
            arenaCamera = Camera.main;
            Graphic.Bars = bars.Values;
        }

        public void OnPointerEnter(PointerEventData data)
        {
            hovered = true;
            eventCamera = data.enterEventCamera;
        }

        public void OnPointerExit(PointerEventData data) => hovered = false;

        private void LateUpdate()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current != world)
            {
                Disconnect();
                world = current;
                if (world != null && world.IsCreated)
                    walls = world.EntityManager.CreateEntityQuery(typeof(WallPaint), typeof(ArenaWallTriangle));
            }

            if (world == null || !world.IsCreated || arenaCamera == null) return;

            bool hasPointer = TryGetPointer(out var pointer);
            float now = Time.unscaledTime;
            bool redraw = false;
            var manager = world.EntityManager;
            using var entities = walls.ToEntityArray(Allocator.Temp);
            removed.Clear();
            foreach (var entity in bars.Keys) removed.Add(entity);

            foreach (var entity in entities)
            {
                removed.Remove(entity);
                var paint = manager.GetComponentData<WallPaint>(entity);
                float blue = paint.Blue;
                float red = paint.Red;
                if (!bars.TryGetValue(entity, out var bar))
                {
                    bar = new WallPaintBarState { Blue = blue, Red = red, Capacity = paint.Capacity };
                    bars.Add(entity, bar);
                }

                if (bar.Blue != blue || bar.Red != red || bar.Capacity != paint.Capacity)
                    bar.VisibleUntil = now + ChangeDuration;
                bar.Blue = blue;
                bar.Red = red;
                bar.Capacity = paint.Capacity;

                if (!hasPointer && bar.Alpha <= 0 && now >= bar.VisibleUntil) continue;

                var minimum = new float2(float.PositiveInfinity);
                var maximum = new float2(float.NegativeInfinity);
                bool pointed = false;
                var triangles = manager.GetBuffer<ArenaWallTriangle>(entity, true);
                foreach (var triangle in triangles)
                {
                    minimum = math.min(minimum, math.min(triangle.A, math.min(triangle.B, triangle.C)));
                    maximum = math.max(maximum, math.max(triangle.A, math.max(triangle.B, triangle.C)));
                    if (hasPointer && !pointed) pointed = ArenaFieldGeometry.ContainsPoint(triangle, pointer);
                }

                float target = pointed || now < bar.VisibleUntil ? 1 : 0;
                if (target == 0 && bar.Alpha <= 0) continue;
                redraw = true;
                bar.Alpha = Mathf.MoveTowards(bar.Alpha, target, Time.unscaledDeltaTime / FadeDuration);
                bar.OnScreen = triangles.Length > 0;
                if (!bar.OnScreen) continue;

                var anchor = arenaCamera.WorldToViewportPoint(new Vector3((minimum.x + maximum.x) * 0.5f, maximum.y, 0));
                bar.OnScreen = anchor.z > 0 && anchor.x >= 0 && anchor.x <= 1 && anchor.y >= 0 && anchor.y <= 1;
                bar.Anchor = viewport.rect.min + new Vector2(anchor.x * viewport.rect.width,
                    anchor.y * viewport.rect.height + VerticalOffset);
            }

            foreach (var entity in removed) bars.Remove(entity);
            if (redraw || removed.Count > 0) Graphic.SetVerticesDirty();
        }

        private bool TryGetPointer(out float2 pointer)
        {
            pointer = default;
            if (!hovered || Mouse.current == null) return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,
                Mouse.current.position.ReadValue(), eventCamera, out var local);
            if (!viewport.rect.Contains(local)) return false;

            var uv = (local - viewport.rect.min) / viewport.rect.size;
            var position = arenaCamera.ViewportToWorldPoint(new Vector3(uv.x, uv.y, -arenaCamera.transform.position.z));
            pointer = new float2(position.x, position.y);
            return true;
        }

        private void OnDisable()
        {
            hovered = false;
            bars.Clear();
            if (Graphic != null) Graphic.SetVerticesDirty();
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) walls.Dispose();
            world = null;
            bars.Clear();
            if (Graphic != null) Graphic.SetVerticesDirty();
        }
    }
}
