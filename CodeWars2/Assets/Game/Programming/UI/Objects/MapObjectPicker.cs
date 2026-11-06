using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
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
        private readonly HashSet<int> referenceIds = new HashSet<int>();
        private MapObjectFieldView pending;
        private World referenceWorld;
        private float nextReferenceCheck;

        private void OnDisable() => pending = null;

        internal bool IsPicking(MapObjectFieldView field) => pending == field;

        internal void Begin(MapObjectFieldView field)
        {
            pending = field;
            Editor.Feedback.text = "Выбери объект на поле · Esc — отмена";
        }

        internal bool IsReferenceMissing(int id)
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return false;

            if (referenceWorld != world || Time.unscaledTime >= nextReferenceCheck)
            {
                referenceWorld = world;
                nextReferenceCheck = Time.unscaledTime + 0.25f;
                referenceIds.Clear();
                using var query = world.EntityManager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation));
                using var ids = query.ToComponentDataArray<ObjectReferenceId>(Allocator.Temp);
                foreach (var reference in ids)
                    if (reference.Value != 0) referenceIds.Add(reference.Value);
            }

            return referenceIds.Count != 0 && !referenceIds.Contains(id);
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
            if (eventData.button != PointerEventData.InputButton.Left || pending == null) return;
            if (!pending.CanPick)
            {
                pending = null;
                return;
            }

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
                float radius = manager.HasComponent<ModulePickup>(entity)
                    ? manager.GetComponentData<ModulePickup>(entity).Radius
                    : manager.HasComponent<WorldObject>(entity) ? 1.2f * pose.Scale : 0.8f;
                if (distance > radius || distance >= best) continue;
                selected = entity;
                best = distance;
            }
            if (selected == Entity.Null)
            {
                Editor.Feedback.text = "Здесь нет объекта. Выбери модуль, кружок, постройку или робота.";
                return;
            }

            int reference = manager.GetComponentData<ObjectReferenceId>(selected).Value;
            string label = manager.HasComponent<RobotIdentity>(selected) ? "Робот" :
                manager.GetComponentData<WorldObject>(selected).Type switch
                {
                    WorldObjectType.MovablePoi => "Кружок",
                    WorldObjectType.PlayerBase => "База",
                    WorldObjectType.Module => "Модуль",
                    _ => "Постройка"
                };
            pending.Field.SetValue(reference + "|" + label + " №" + reference);
            pending = null;
            nextReferenceCheck = 0;
            Editor.SaveMapObjectSelection();
        }
    }
}
