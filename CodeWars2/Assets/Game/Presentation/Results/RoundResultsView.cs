using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Arena;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Results
{
    public sealed class RoundResultsView : MonoBehaviour
    {
        public GameObject Panel;
        public RectTransform PileArea;
        public RawImage ArenaImage;
        public Image[] Tiles;
        public Text Heading;
        public Text BlueCount;
        public Text RedCount;
        public Text Detail;
        public Button SkipButton;
        [Min(0.1f)] public float CollectionSeconds = 3;
        [Min(0.1f)] public float FlightSeconds = 0.8f;

        private World world;
        private EntityQuery query;
        private ScoredCell[] snapshot;
        private Vector2[] sources;
        private float sourceTileSize;
        private RoundResult result;
        private float elapsed;
        private bool shown;
        private bool complete;
        private Vector2 lastPileSize;
        private float completedAt;

        private void Start() => SkipButton.onClick.AddListener(Skip);

        private void Update()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                query = world.EntityManager.CreateEntityQuery(typeof(RoundResult), typeof(ScoredCell));
                shown = false;
            }
            if (query.IsEmptyIgnoreFilter) return;
            if (!query.GetSingleton<RoundResult>().Counted)
            {
                shown = false;
                Panel.SetActive(false);
                return;
            }

            if (!shown)
            {
                result = query.GetSingleton<RoundResult>();
                var buffer = world.EntityManager.GetBuffer<ScoredCell>(query.GetSingletonEntity());
                using var cells = buffer.ToNativeArray(Allocator.Temp);
                snapshot = cells.ToArray();
                Show();
            }
            elapsed += Time.unscaledDeltaTime;
            if (!complete || lastPileSize != PileArea.rect.size) Animate();
            if (complete && elapsed >= completedAt + 1.5f)
            {
                var entity = query.GetSingletonEntity();
                var state = world.EntityManager.GetComponentData<MatchState>(entity);
                state.NextRoundRequested = true;
                world.EntityManager.SetComponentData(entity, state);
            }
        }

        private void Show()
        {
            shown = true;
            complete = false;
            completedAt = float.PositiveInfinity;
            elapsed = 0;
            Panel.SetActive(true);
            Canvas.ForceUpdateCanvases();
            sources = new Vector2[snapshot.Length];
            var camera = Camera.main;
            sourceTileSize = Mathf.Abs(camera.WorldToViewportPoint(Vector3.right).x
                - camera.WorldToViewportPoint(Vector3.zero).x) * ArenaImage.rectTransform.rect.width;
            for (int i = 0; i < snapshot.Length; i++)
            {
                var center = CellCoordinates.Center(snapshot[i].Coordinate);
                var viewport = camera.WorldToViewportPoint(new Vector3(center.x, center.y, 0));
                var rect = ArenaImage.rectTransform.rect;
                var point = ArenaImage.rectTransform.TransformPoint(new Vector3(
                    Mathf.LerpUnclamped(rect.xMin, rect.xMax, viewport.x), Mathf.LerpUnclamped(rect.yMin, rect.yMax, viewport.y), 0));
                sources[i] = PileArea.InverseTransformPoint(point);
            }

            for (int i = 0; i < Tiles.Length; i++)
            {
                Tiles[i].gameObject.SetActive(i < snapshot.Length);
                if (i < snapshot.Length) Tiles[i].color = TerritoryPalette.Color(snapshot[i].Owner);
            }
            SkipButton.gameObject.SetActive(snapshot.Length > 0);
        }

        private void Animate()
        {
            int blueIndex = 0;
            int redIndex = 0;
            int blueArrived = 0;
            int redArrived = 0;
            int maximum = Mathf.Max(result.BlueCells, result.RedCells);
            float size = ResultPileLayout.TileSize(maximum, PileArea.rect);

            for (int i = 0; i < snapshot.Length; i++)
            {
                bool red = snapshot[i].Owner == TerritoryOwner.Red;
                int index = red ? redIndex++ : blueIndex++;
                int count = red ? result.RedCells : result.BlueCells;
                var target = ResultPileLayout.Position(index, count, maximum, red, PileArea.rect);
                float delay = CollectionSeconds * i / Mathf.Max(1, snapshot.Length);
                float t = Mathf.Clamp01((elapsed - delay) / FlightSeconds);
                float eased = t * t * (3 - 2 * t);
                var tile = Tiles[i].rectTransform;
                tile.anchoredPosition = Vector2.Lerp(sources[i], target, eased)
                    + Vector2.up * (Mathf.Sin(t * Mathf.PI) * PileArea.rect.height * 0.18f);
                tile.sizeDelta = Vector2.one * Mathf.Lerp(sourceTileSize, size, eased);
                tile.localRotation = Quaternion.Euler(0, 0, ResultPileLayout.Angle(index) * eased);
                if (t < 1) continue;
                if (red) redArrived++;
                else blueArrived++;
            }

            BlueCount.text = (blueArrived + result.BlueFigurePaint).ToString();
            RedCount.text = (redArrived + result.RedFigurePaint).ToString();
            complete = blueArrived == result.BlueCells && redArrived == result.RedCells;
            if (complete && float.IsPositiveInfinity(completedAt)) completedAt = elapsed;
            lastPileSize = PileArea.rect.size;
            Heading.text = complete
                ? result.BlueScore == result.RedScore ? "НИЧЬЯ" : result.BlueScore > result.RedScore ? "ПОБЕДА СИНИХ" : "ПОБЕДА КРАСНЫХ"
                : "СОБИРАЕМ ТЕРРИТОРИЮ";
            Detail.text = complete
                ? $"Клетки: {result.BlueCells} : {result.RedCells} · Фигуры: {result.BlueFigurePaint} : {result.RedFigurePaint}"
                : "Клетки собираются в кучи · вместимость фигур уже учтена в очках";
            SkipButton.gameObject.SetActive(!complete);
        }

        private void Skip() => elapsed = CollectionSeconds + FlightSeconds;

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) query.Dispose();
            world = null;
        }
    }
}
