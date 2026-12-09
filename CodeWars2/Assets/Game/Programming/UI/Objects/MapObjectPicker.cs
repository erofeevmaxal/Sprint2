using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using UBlockly;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class MapObjectPicker : MonoBehaviour, IPointerClickHandler
    {
        public NativeProgrammingEditor Editor;
        public Camera ArenaCamera;

        private readonly MapObjectTargets objects = new MapObjectTargets();
        private readonly MapAreaTargets areas = new MapAreaTargets();
        private MapSelectionOverlay overlay;
        private MapObjectFieldView pending;
        private Field pendingField;
        private Vector2? firstCorner;
        private MapReference selected;
        private float nextZoneRefresh;
        private int pickedFrame = -1;

        internal bool BlocksRobotInspection => pending != null || pickedFrame == Time.frameCount;

        private void Awake() => overlay = GetComponentInChildren<MapSelectionOverlay>(true);

        private void OnDisable()
        {
            ResetPick();
            selected = default;
        }

        internal bool IsPicking(MapObjectFieldView field) => pending == field && field.Field == pendingField;

        internal void Begin(MapObjectFieldView field)
        {
            if (!Editor.CanEditBlocks) return;

            ResetPick();
            pending = field;
            pendingField = field.Field;
            Editor.Feedback.text = pendingField.SourceBlock.Type switch
            {
                MapReference.PointBlock => "Укажи точку на поле · Esc — отмена",
                MapReference.AreaBlock => "Клик по зоне или два угла · Shift + клик — начать прямоугольник в зоне",
                _ => "Выбери объект на поле · Esc — отмена"
            };
        }

        internal bool IsReferenceMissing(int id)
        {
            objects.Refresh();
            return objects.Count != 0 && !objects.TryGet(id, out _);
        }

        private void Update()
        {
            if (!Editor.CanEditBlocks || (pending != null && !IsPendingValid())) ResetPick();

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame && pending != null)
            {
                ResetPick();
                Editor.Feedback.text = "Выбор на поле отменён.";
            }

            if (!Editor.CanEditBlocks || !keyboard.deleteKey.wasPressedThisFrame ||
                selected.Kind == MapReferenceKind.None || overlay == null || !overlay.Visible) return;
            if (Editor.GetComponent<ProgramBlockSelection>() is { HandlesDelete: true }) return;

            var focus = EventSystem.current?.currentSelectedGameObject;
            if (focus != null && focus.GetComponentInParent<InputField>() != null) return;

            Editor.RemoveMapSelection(selected);
            selected = default;
        }

        private void LateUpdate()
        {
            if (overlay == null || !Editor.IsInitialized) return;
            if (!overlay.Visible) selected = default;
            if (overlay.Visible)
            {
                objects.Refresh();
                var world = World.DefaultGameObjectInjectionWorld;
                if (world != null && world.IsCreated && Time.unscaledTime >= nextZoneRefresh)
                {
                    areas.Refresh(world.EntityManager);
                    nextZoneRefresh = Time.unscaledTime + 0.25f;
                }
            }
            overlay.Refresh(ArenaCamera, objects, areas, Editor.MapSelections, selected, firstCorner);
            if (selected.Kind != MapReferenceKind.None && !overlay.HasMarker(selected)) selected = default;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !Editor.CanEditBlocks) return;
            if (IsPendingValid()) pickedFrame = Time.frameCount;

            var viewport = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position,
                    eventData.pressEventCamera, out var local) || !viewport.rect.Contains(local)) return;

            var hit = overlay == null ? default : overlay.Hit(local, pending != null);
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var rect = viewport.rect;
            Vector2 location = ArenaCamera.ViewportToWorldPoint(new Vector3(
                (local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height, -ArenaCamera.transform.position.z));
            if (!IsPendingValid())
            {
                ResetPick();
                selected = hit;
                objects.Refresh();
                int objectId = objects.Find(location);
                if (objects.TryGet(objectId, out var clicked))
                {
                    if (Editor.Workspace.Toolbox is ProgrammingToolbox toolbox) toolbox.ShowRelated(clicked.Label);
                    if (eventData.clickCount == 2)
                        CreateReference(MapReference.ObjectBlock, "OBJECT", new MapReference(MapReferenceKind.Object, objectId), $"{clicked.Label} №{objectId}");
                }
                else if (eventData.clickCount == 2 && MapAreaTargets.OnField(world.EntityManager, location))
                {
                    var point = Position(location);
                    CreateReference(MapReference.PointBlock, "POINT", new MapReference(MapReferenceKind.Point, minimum: point), PointLabel(point));
                }
                if (selected.Kind != MapReferenceKind.None)
                    Editor.Feedback.text = "Delete — убрать выделение и все ссылки на него.";
                return;
            }

            switch (pendingField.SourceBlock.Type)
            {
                case MapReference.PointBlock:
                    if (hit.Kind == MapReferenceKind.Point) Bind(hit, PointLabel(hit.Minimum));
                    else if (MapAreaTargets.OnField(world.EntityManager, location))
                    {
                        var point = Position(location);
                        Bind(new MapReference(MapReferenceKind.Point, minimum: point), PointLabel(point));
                    }
                    else Editor.Feedback.text = "Укажи точку внутри поля.";
                    break;
                case MapReference.AreaBlock:
                    PickArea(world.EntityManager, location, hit);
                    break;
                default:
                    objects.Refresh();
                    int id = objects.Find(location);
                    if (objects.TryGet(id, out var target))
                        Bind(new MapReference(MapReferenceKind.Object, id), $"{target.Label} №{id}");
                    else Editor.Feedback.text = "Здесь нет объекта. Выбери объект на поле.";
                    break;
            }
        }

        private void PickArea(EntityManager manager, Vector2 location, MapReference hit)
        {
            if (!firstCorner.HasValue)
            {
                bool forceRectangle = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                if (!forceRectangle)
                {
                    if (hit.Kind == MapReferenceKind.Rectangle)
                    {
                        Bind(hit, "Прямоугольник");
                        return;
                    }

                    areas.Refresh(manager);
                    var zone = areas.FindZone(location);
                    if (zone.Kind != MapReferenceKind.None)
                    {
                        Bind(zone, $"Зона №{zone.Id}");
                        return;
                    }
                }

                if (MapAreaTargets.OnField(manager, location))
                {
                    firstCorner = location;
                    Editor.Feedback.text = "Укажи противоположный угол · Esc — отмена";
                }
                else Editor.Feedback.text = "Укажи первый угол внутри поля.";
                return;
            }

            var minimum = Vector2.Min(firstCorner.Value, location);
            var maximum = Vector2.Max(firstCorner.Value, location);
            var bounds = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            if (bounds.width < 0.05f || bounds.height < 0.05f)
            {
                Editor.Feedback.text = "Углы должны задавать прямоугольник.";
                return;
            }

            if (!MapAreaTargets.OnField(manager, location) || MapAreaTargets.CrossesWall(manager, bounds))
            {
                Editor.Feedback.text = "Область должна быть внутри поля и не пересекать стену. Укажи другой угол.";
                return;
            }

            Bind(new MapReference(MapReferenceKind.Rectangle, minimum: Position(minimum), maximum: Position(maximum)),
                "Прямоугольник");
        }

        private void CreateReference(string type, string field, MapReference reference, string label)
        {
            Editor.CaptureBlockEdit();
            var block = ProgramBlockDefaults.New(Editor.Workspace, type);
            block.SetFieldValue(field, reference.Encode() + "|" + label);
            var content = Editor.Workspace.CodingArea;
            var scroll = content.GetComponentInParent<ScrollRect>();
            var center = content.InverseTransformPoint(scroll.viewport.TransformPoint(scroll.viewport.rect.center));
            Editor.Workspace.GetBlockView(block).XY = new Vector2(center.x, center.y) + new Vector2(20, -20);
            Editor.CaptureBlockEdit();
        }

        private bool IsPendingValid() => pending != null && pending.CanPick && pending.Field == pendingField;

        private void Bind(MapReference reference, string label)
        {
            pendingField.SetValue(reference.Encode() + "|" + label);
            ResetPick();
            selected = default;
            Editor.SaveMapSelection();
        }

        private void ResetPick()
        {
            pending = null;
            pendingField = null;
            firstCorner = null;
        }

        private static PositionValue Position(Vector2 point) => new PositionValue(point.x, point.y);
        private static string PointLabel(PositionValue point) => $"Флажок ({point.X:0.##}, {point.Y:0.##})";
    }
}
