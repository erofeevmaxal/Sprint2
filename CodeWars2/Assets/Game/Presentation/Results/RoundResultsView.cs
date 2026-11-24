using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Arena;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Results
{
    public sealed class RoundResultsView : MonoBehaviour
    {
        public GameObject Panel;
        public RectTransform PileArea;
        public Image[] Tiles;
        public Text Heading;
        public Text BlueCount;
        public Text RedCount;
        public Text Detail;

        private World world;
        private EntityQuery query;
        private ScoredCell[] snapshot;
        private Vector2 lastPileSize;
        private float advanceAt;
        private bool shown;

        private void Update()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                query = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(RoundResult), typeof(ScoredCell));
                shown = false;
            }
            if (query.IsEmptyIgnoreFilter) return;

            var result = query.GetSingleton<RoundResult>();
            if (!result.Counted)
            {
                shown = false;
                Panel.SetActive(false);
                return;
            }

            var entity = query.GetSingletonEntity();
            if (!shown)
            {
                snapshot = world.EntityManager.GetBuffer<ScoredCell>(entity, true).AsNativeArray().ToArray();
                Show(result);
                advanceAt = Time.unscaledTime + 1.5f;
                shown = true;
            }
            else if (lastPileSize != PileArea.rect.size)
            {
                LayoutTiles(result);
            }

            if (Time.unscaledTime < advanceAt) return;
            var state = world.EntityManager.GetComponentData<MatchState>(entity);
            if (state.NextRoundRequested) return;
            state.NextRoundRequested = true;
            world.EntityManager.SetComponentData(entity, state);
        }

        private void Show(RoundResult result)
        {
            BlueCount.text = result.BlueScore.ToString();
            RedCount.text = result.RedScore.ToString();
            Heading.text = result.BlueScore == result.RedScore ? "НИЧЬЯ"
                : result.BlueScore > result.RedScore ? "ПОБЕДА СИНИХ" : "ПОБЕДА КРАСНЫХ";
            Detail.text = $"Клетки: {result.BlueCells} : {result.RedCells} · Фигуры: {result.BlueFigurePaint} : {result.RedFigurePaint}";

            Panel.SetActive(true);
            LayoutTiles(result);
        }

        private void LayoutTiles(RoundResult result)
        {
            var bounds = PileArea.rect;
            int maximum = Mathf.Max(result.BlueCells, result.RedCells);
            float size = ResultPileLayout.TileSize(maximum, bounds);
            int blueIndex = 0;
            int redIndex = 0;

            for (int i = 0; i < Tiles.Length; i++)
            {
                var tile = Tiles[i];
                bool visible = i < snapshot.Length;
                tile.gameObject.SetActive(visible);
                if (!visible) continue;

                var owner = snapshot[i].Owner;
                bool red = owner == TerritoryOwner.Red;
                int index = red ? redIndex++ : blueIndex++;
                int count = red ? result.RedCells : result.BlueCells;
                tile.color = TerritoryPalette.Color(owner);
                tile.rectTransform.anchoredPosition = ResultPileLayout.Position(index, count, maximum, red, bounds);
                tile.rectTransform.sizeDelta = Vector2.one * size;
                tile.rectTransform.localRotation = Quaternion.Euler(0, 0, ResultPileLayout.Angle(index));
            }

            lastPileSize = bounds.size;
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) query.Dispose();
            world = null;
        }
    }
}
