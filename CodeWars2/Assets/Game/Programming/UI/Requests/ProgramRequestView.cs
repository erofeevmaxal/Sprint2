using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgramRequestView : MonoBehaviour, IPointerClickHandler
    {
        public GameObject Panel;
        public RequestCooldownRing[] Rings;
        public Text[] Captions;

        private static readonly string[] Buttons = { "ЛКМ", "ПКМ" };
        private readonly Entity[] slots = new Entity[2];
        private readonly MapObjectTargets objects = new MapObjectTargets();
        private Camera arenaCamera;
        private World world;

        private void Awake() => arenaCamera = Camera.main;

        private void Update()
        {
            world = World.DefaultGameObjectInjectionWorld;
            bool running = TryMatch(out var state, out int player) && state.Running;
            if (Panel.activeSelf != running) Panel.SetActive(running);
            if (!running) return;

            slots[0] = slots[1] = Entity.Null;
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(ProgramExecutor), typeof(ProgramExecution), typeof(PlayerProgramInput));
            using var entities = query.ToEntityArray(Allocator.Temp);
            int waiting = 0;
            foreach (var entity in entities)
            {
                var executor = manager.GetComponentData<ProgramExecutor>(entity);
                if (executor.Player != player) continue;
                var execution = manager.GetComponentObject<ProgramExecution>(entity);
                if (execution.Request.Pending != PlayerRequestKind.None && waiting < slots.Length)
                    slots[waiting++] = entity;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                var execution = slots[i] == Entity.Null ? null : manager.GetComponentObject<ProgramExecution>(slots[i]);
                var pending = execution?.Request.Pending ?? PlayerRequestKind.None;
                double remaining = (execution?.Request.ReadyAt ?? 0) - world.Time.ElapsedTime;
                float progress = state.RequestCooldownSeconds <= 0
                    ? 1 : 1 - Mathf.Clamp01((float)(remaining / state.RequestCooldownSeconds));
                Rings[i].Show(progress, pending != PlayerRequestKind.None);
                string robot = slots[i] == Entity.Null ? "" : $"Р{manager.GetComponentData<ProgramExecutor>(slots[i]).ProgramSlot + 1} · ";
                Captions[i].text = robot + (pending switch
                {
                    PlayerRequestKind.Point => $"{Buttons[i]} · точка",
                    PlayerRequestKind.Object => $"{Buttons[i]} · объект",
                    _ => Buttons[i]
                });
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Panel.activeSelf || world == null || !world.IsCreated || arenaCamera == null) return;

            int slot = eventData.button switch
            {
                PointerEventData.InputButton.Left => 0,
                PointerEventData.InputButton.Right => 1,
                _ => -1
            };
            if (slot < 0 || slots[slot] == Entity.Null) return;

            var manager = world.EntityManager;
            if (!manager.Exists(slots[slot])) return;
            var request = manager.GetComponentObject<ProgramExecution>(slots[slot]).Request;
            if (request.Pending == PlayerRequestKind.None) return;

            var viewport = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position,
                    eventData.pressEventCamera, out var local) || !viewport.rect.Contains(local)) return;

            var rect = viewport.rect;
            Vector2 point = arenaCamera.ViewportToWorldPoint(new Vector3((local.x - rect.xMin) / rect.width,
                (local.y - rect.yMin) / rect.height, -arenaCamera.transform.position.z));
            var answer = new PlayerProgramInput { Kind = request.Pending, Sequence = request.Sequence };
            if (answer.Kind == PlayerRequestKind.Point)
            {
                answer.Point = new float2(point.x, point.y);
                if (!ArenaFieldGeometry.Contains(manager, answer.Point)) return;
            }
            else
            {
                objects.Refresh();
                answer.ObjectId = objects.Find(point);
                if (answer.ObjectId == 0) return;
            }
            manager.SetComponentData(slots[slot], answer);
        }

        private bool TryMatch(out MatchState state, out int player)
        {
            state = default;
            player = default;
            if (world == null || !world.IsCreated) return false;

            using var query = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings));
            if (!query.TryGetSingleton(out state)) return false;

            player = query.GetSingleton<LocalMatchSettings>().Player;
            return true;
        }
    }
}
