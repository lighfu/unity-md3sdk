using UnityEngine;
using UnityEngine.UIElements;

namespace AjisaiFlow.MD3SDK.Editor
{
    public enum MD3GridMode
    {
        /// <summary>Fixed column count — cells stretch to fill container width.</summary>
        FixedColumns,
        /// <summary>Fixed cell width — columns auto-calculated, cells stay at exact width.</summary>
        FixedCellWidth,
        /// <summary>Dynamic cell width — columns auto-calculated from min width, cells stretch to fill remaining space.</summary>
        DynamicCellWidth,
    }

    /// <summary>
    /// Grid layout that wraps children into columns with optional gap.
    /// Three modes:
    /// - FixedColumns: MD3Grid(columns, gap) — cell width = container / columns
    /// - FixedCellWidth: MD3Grid(FixedCellWidth, cellWidth, gap) — cells stay fixed,余白 remains
    /// - DynamicCellWidth: MD3Grid(DynamicCellWidth, minCellWidth, gap) — cells stretch to fill width
    /// Implemented via flex-wrap since Unity 2022 UI Toolkit lacks CSS Grid.
    /// </summary>
    public class MD3Grid : VisualElement
    {
        public new class UxmlFactory : MD3UxmlFactory<MD3Grid, UxmlTraits> { }
        public new class UxmlTraits : MD3UxmlTraits<MD3Grid>
        {
            readonly UxmlEnumAttributeDescription<MD3GridMode> _mode = new UxmlEnumAttributeDescription<MD3GridMode> { name = "grid-mode", defaultValue = MD3GridMode.FixedColumns };
            readonly UxmlIntAttributeDescription _columns = new UxmlIntAttributeDescription { name = "columns", defaultValue = 2 };
            readonly UxmlFloatAttributeDescription _gap = new UxmlFloatAttributeDescription { name = "gap", defaultValue = MD3Spacing.S };
            readonly UxmlFloatAttributeDescription _cellWidth = new UxmlFloatAttributeDescription { name = "cell-width", defaultValue = 120f };
            readonly UxmlFloatAttributeDescription _minCellWidth = new UxmlFloatAttributeDescription { name = "min-cell-width", defaultValue = 250f };

            public override MD3Grid CreateElement(IUxmlAttributes bag, CreationContext cc) => new MD3Grid();

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var el = (MD3Grid)ve;
                el._mode = _mode.GetValueFromBag(bag, cc);
                el._requestedColumns = Mathf.Max(1, _columns.GetValueFromBag(bag, cc));
                el._columns = el._requestedColumns;
                el._gap = _gap.GetValueFromBag(bag, cc);
                el._cellWidth = Mathf.Max(1f, _cellWidth.GetValueFromBag(bag, cc));
                el.MinCellWidth = _minCellWidth.GetValueFromBag(bag, cc);
                el._lastWidth = float.NaN;
                base.Init(ve, bag, cc);
                using (var evt = GeometryChangedEvent.GetPooled(Rect.zero, el.layout))
                    el.OnGeometryChanged(evt);
            }
        }

        int _requestedColumns;
        int _columns;
        float _gap;
        float _cellWidth;
        MD3GridMode _mode;

        /// <summary>FixedColumns モードで1カラムに折り畳む最小セル幅 (px)。0 で無効。</summary>
        public float MinCellWidth { get; set; } = 250f;

        public MD3Grid() : this(2) { }

        /// <summary>Fixed column count mode — cells stretch to fill container width.</summary>
        public MD3Grid(int columns, float gap = MD3Spacing.S)
        {
            _mode = MD3GridMode.FixedColumns;
            _requestedColumns = Mathf.Max(1, columns);
            _columns = _requestedColumns;
            _gap = gap;
            _cellWidth = 0;
            Init();
        }

        /// <summary>
        /// Auto-column mode with fixed or dynamic cell width.
        /// FixedCellWidth: cells stay at exact cellWidth, remaining space is unused.
        /// DynamicCellWidth: cellWidth is minimum, cells stretch to fill container.
        /// </summary>
        public MD3Grid(MD3GridMode mode, float cellWidth, float gap = MD3Spacing.S)
        {
            _mode = mode == MD3GridMode.FixedColumns ? MD3GridMode.DynamicCellWidth : mode;
            _cellWidth = Mathf.Max(1f, cellWidth);
            _gap = gap;
            _requestedColumns = 1;
            _columns = 1;
            Init();
        }

        void Init()
        {
            AddToClassList("md3-grid");
            style.flexDirection = FlexDirection.Row;
            style.flexWrap = Wrap.Wrap;
            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        float _lastWidth;
        int _lastChildCount = -1;

        void OnGeometryChanged(GeometryChangedEvent evt)
        {
            // evt.newRect.width を使って最新の幅を取得
            float containerWidth = evt.newRect.width;
            if (float.IsNaN(containerWidth) || containerWidth <= 0) return;

            // padding を差し引いた実際の利用可能幅
            float pl = resolvedStyle.paddingLeft;
            float pr = resolvedStyle.paddingRight;
            if (!float.IsNaN(pl)) containerWidth -= pl;
            if (!float.IsNaN(pr)) containerWidth -= pr;
            if (containerWidth <= 0) return;

            // 幅が変わっていなければスキップ (子マージン変更の連鎖を防止)
            if (Mathf.Abs(containerWidth - _lastWidth) < 0.5f && _lastChildCount == childCount) return;
            _lastWidth = containerWidth;
            _lastChildCount = childCount;

            if (_mode == MD3GridMode.FixedColumns)
            {
                // レスポンシブ: セル幅が MinCellWidth を下回る場合カラム数を減らす
                if (MinCellWidth > 0)
                {
                    int maxCols = Mathf.Max(1, Mathf.FloorToInt((containerWidth + _gap) / (MinCellWidth + _gap)));
                    _columns = Mathf.Min(_requestedColumns, maxCols);
                }
                else
                {
                    _columns = _requestedColumns;
                }
            }
            else
            {
                _columns = Mathf.Max(1, Mathf.FloorToInt((containerWidth + _gap) / (_cellWidth + _gap)));
            }

            float totalGapWidth = _gap * (_columns - 1);
            float cellWidth;
            switch (_mode)
            {
                case MD3GridMode.FixedCellWidth:
                    cellWidth = _cellWidth;
                    break;
                case MD3GridMode.DynamicCellWidth:
                case MD3GridMode.FixedColumns:
                default:
                    // Floor で切り捨て — 合計がコンテナ幅を超えないことを保証
                    cellWidth = Mathf.Floor((containerWidth - totalGapWidth) / _columns);
                    break;
            }

            for (int i = 0; i < childCount; i++)
            {
                var child = ElementAt(i);
                int col = i % _columns;

                // 最終列のセルは余った端数ピクセルを吸収
                float w = (col == _columns - 1)
                    ? containerWidth - cellWidth * (_columns - 1) - totalGapWidth
                    : cellWidth;

                child.style.width = w;
                child.style.marginBottom = _gap;
                child.style.marginRight = (col < _columns - 1) ? _gap : 0;
                child.style.marginLeft = 0;
            }
        }
    }
}
