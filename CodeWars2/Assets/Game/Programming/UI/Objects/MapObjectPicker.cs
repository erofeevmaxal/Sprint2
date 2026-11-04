using Sprint2.Affiliation;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
using UBlockly;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Sprint2.Programming
{
    public sealed class MapObjectPicker : MonoBehaviour, IPointerClickHandler
    {
        public NativeProgrammingEditor Editor;
        public Camera ArenaCamera;
        private static MapObjectPicker active;
        private Field pending;

        private void OnEnable() => active = this;
        private void OnDisable()
        {
            pending = null;
            if (active == this) active = null;
        }

        public static void Begin(Field field)
        {
            if (active == null) return;
            active.pending = field;
            active.Editor.Feedback.text = "Выбери объект на поле · Esc — отмена";
        }

        private void Update()
        {
            if (pending != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                pending = null;
                Editor.Feedback.text = "Выбор объекта отменён.";
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (pending == null || eventData.button != PointerEventData.InputButton.Left) return;
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var viewport = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, eventData.pressEventCamera, out var point);
            var rect = viewport.rect;
            Vector3 location = ArenaCamera.ViewportToWorldPoint(new Vector3(
                (point.x - rect.xMin) / rect.width, (point.y - rect.yMin) / rect.height, -ArenaCamera.transform.position.z));

            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation));
            using var entities = query.ToEntityArray(Allocator.Temp);
            Entity selected = Entity.Null;
            float best = float.MaxValue;
            foreach (var entity in entities)
            {
                int id = manager.GetComponentData<ObjectReferenceId>(entity).Value;
                if (id == 0) continue;
                var pose = manager.GetComponentData<LocalTransform>(entity);
                float distance = math.distance(pose.Position.xy, new float2(location.x, location.y));
                float radius = manager.HasComponent<WorldObject>(entity) ? 1.2f * pose.Scale : 0.8f;
                if (distance > radius || distance >= best) continue;
                selected = entity;
                best = distance;
            }
            if (selected == Entity.Null)
            {
                Editor.Feedback.text = "Здесь нет объекта. Выбери кружок, постройку или робота.";
                return;
            }

            int reference = manager.GetComponentData<ObjectReferenceId>(selected).Value;
            string label = manager.HasComponent<RobotIdentity>(selected) ? "Робот" :
                manager.GetComponentData<WorldObject>(selected).Type switch
                {
                    WorldObjectType.MovablePoi => "Кружок",
                    WorldObjectType.PlayerBase => "База",
                    _ => "Постройка"
                };
            pending.SetValue(reference + "|" + label + " №" + reference);
            pending = null;
            Editor.Feedback.text = label + " выбран. Ссылка сохранена в блоке.";
        }
    }
}
