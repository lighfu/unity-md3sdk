# UXML での UI 記述

MD3 SDK の公開 UI コンポーネントは、Unity 2022.3 以降の UXML と UI Builder から利用できます。配置と初期値を `.uxml`、見た目を `.uss`、イベントとデータ処理を C# に記述します。既存の C# コンストラクターも引き続き使用できます。

## 最小構成

`Assets/Editor/Settings.uxml`:

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements"
         xmlns:md3="AjisaiFlow.MD3SDK.Editor">
    <md3:MD3ThemeScope mode="Auto">
        <md3:MD3Column gap="12" padding="16">
            <md3:MD3Text text="設定" text-style="TitleMedium" />
            <md3:MD3TextField name="display-name" label="表示名" value="Alice" />
            <md3:MD3Row gap="8">
                <md3:MD3Spacer />
                <md3:MD3Button name="save" text="保存" icon="Save" button-style="Filled" />
            </md3:MD3Row>
        </md3:MD3Column>
    </md3:MD3ThemeScope>
</ui:UXML>
```

`MD3ThemeScope` は SDK のテーマ・コンポーネント USS を読み込みます。テーマは省略時に `Auto`、配色の種は `seed-color="#6750A4"` のように指定できます。スコープは入れ子にでき、内側のコンポーネントに別の配色やフォントを適用できます。既に C# で `MD3Theme.ApplyTo` しているルートでは、各ファイルへのスコープ追加は必須ではありません。

EditorWindow への読み込みとイベント登録:

```csharp
using AjisaiFlow.MD3SDK.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class UxmlSettingsWindow : EditorWindow
{
    [MenuItem("Window/My Settings")]
    static void Open() => GetWindow<UxmlSettingsWindow>("Settings");

    void CreateGUI()
    {
        var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
            "Assets/Editor/Settings.uxml");
        asset.CloneTree(rootVisualElement);

        var nameField = rootVisualElement.Q<MD3TextField>("display-name");
        rootVisualElement.Q<MD3Button>("save").clicked += () =>
            Debug.Log("保存: " + nameField.Value);
        nameField.changed += value => Debug.Log("変更: " + value);
    }
}
```

同梱サンプルは [`Samples/Uxml/Settings.uxml`](../Samples/Uxml/Settings.uxml) と [`Settings.uss`](../Samples/Uxml/Settings.uss) です。メニュー **Window > 紫陽花広場 > Unity Material Design 3 SDK > UXML Sample** から開けます。

## UI Builder と USS

UXML を UI Builder で開くと、**Library > Project > Custom Controls (C#)** に MD3 の部品が表示されます。部品を配置し、Inspector で UXML 属性を変更できます。`name` は C# の `Q<T>("name")`、`class` は USS のセレクターに使用します。

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements"
         xmlns:md3="AjisaiFlow.MD3SDK.Editor">
    <Style src="Settings.uss" />
    <md3:MD3ThemeScope class="settings-page">
        <md3:MD3Column class="settings-content" gap="12">
            <md3:MD3Button name="save" class="primary-action" text="保存" />
        </md3:MD3Column>
    </md3:MD3ThemeScope>
</ui:UXML>
```

```css
.settings-page .settings-content {
    padding: 24px;
    max-width: 640px;
    width: 100%;
    align-self: center;
}
.settings-page .primary-action {
    min-width: 120px;
}
```

属性の `padding="16"` や `width="120"` は数値のピクセル指定です。百分率、`auto`、細かい Flexbox の指定には `style="width: 100%;"` または USS を使用します。数値属性に `px` や `%`、C# の `MD3Spacing.L` は書きません。

共通レイアウト属性は明示したときだけインラインスタイルに設定され、USS より優先されます。UI Builder でこれらの属性を削除すると、属性が変更する前のインライン指定または USS・部品の既定値に戻ります。UI Builder でこれらの属性を削除すると、属性が変更する前のインライン指定または USS・部品の既定値に戻ります。同じプロパティをショートカット属性と `style` の両方に重複指定することは避けてください。色をテーマと連動させる場合はテーマの配色を使用し、個別色が必要な部品では `color`、`icon-color` などの専用属性を使用します。

## 共通属性

`name`、`class`、`style`、`tooltip`、`picking-mode`、`focusable`、`view-data-key` など、Unity の標準 VisualElement 属性に対応します。次の属性はすべての MD3 の UXML 部品で使用できます。

| 属性 | 意味 |
|---|---|
| `width`, `height` | 幅・高さ |
| `min-width`, `min-height`, `max-width`, `max-height` | サイズの下限・上限 |
| `padding`, `margin` | 四辺すべての内側・外側余白 |
| `padding-horizontal`, `padding-vertical` | 左右・上下の内側余白 |
| `margin-horizontal`, `margin-vertical` | 左右・上下の外側余白 |
| `padding-top`, `padding-right`, `padding-bottom`, `padding-left` | 辺ごとの内側余白 |
| `margin-top`, `margin-right`, `margin-bottom`, `margin-left` | 辺ごとの外側余白 |
| `radius` | 四隅の角丸 |
| `grow`, `shrink` | `flex-grow`、`flex-shrink` |
| `opacity` | 不透明度。0〜1 に制限されます |

省略時には部品の既定値と USS が使われます。余白の優先順は全体指定 → horizontal/vertical → 各辺です。`MD3ScrollColumn` の共通 `padding` は外側の ScrollView、`content-padding` はスクロールする内容に適用されます。

`MD3Row`、`MD3Column`、`MD3ScrollColumn` の `gap` は Unity 2022.3 に合わせて子要素のマージンで実現しています。同じ方向の子マージンを別途指定する場合は、この間隔処理との重複に注意してください。

## 入れ子と専用の子要素

### 通常の配置・カード・コンテンツ領域

Row、Column、Grid、Center、Constrained、Toolbar は子の部品をそのまま受け取ります。`MD3Constrained` は既定で最大幅 640px、`max-width="800"` などで変更できます。`MD3Grid` は `grid-mode="FixedColumns"` と `columns`、または `FixedCellWidth` / `DynamicCellWidth` と `cell-width` を使用します。固定列モードでは `min-cell-width` より狭くなると列数を減らします。`min-cell-width="0"` でこの折り畳みを無効にできます。

| 親の部品 | UXML の直接の子の配置先 |
|---|---|
| `MD3Card` | タイトル・本文に続くカード内 |
| `MD3ImageCard` | 画像の下の `Content` |
| `MD3Foldout` | 開閉される `Content` |
| `MD3Dialog`, `MD3FullScreenDialog` | ダイアログの `Content` |
| `MD3BottomSheet`, `MD3SideSheet` | スクロール可能な `Content` |
| `MD3Banner`, `MD3TopAppBar` | `Actions` 領域 |
| `MD3ContextMenu` | メニュー本体。`MD3MenuItem` を配置 |

```xml
<md3:MD3Foldout label="詳細" expanded="true">
    <md3:MD3Column gap="8">
        <md3:MD3TextField label="説明" multiline="true" />
        <md3:MD3Checkbox label="公開する" value="true" />
    </md3:MD3Column>
</md3:MD3Foldout>
<md3:MD3ImageCard title="プレビュー" texture="Assets/Images/Preview.png" image-height="160">
    <md3:MD3Button text="開く" />
</md3:MD3ImageCard>
```

`MD3Stack` は最初の子で大きさを決め、後続の子を重ねます。後続の子は既定で全面に広がります。角に小さく重ねる場合は、不要な辺を `auto` にするインラインスタイルまたは独自 USS を指定します。既定の重ね合わせは `.md3-stack__overlay` クラスで適用され、追加の USS やインラインの指定で上書きできます。

```xml
<md3:MD3Stack>
    <md3:MD3Image texture="Assets/Images/Preview.png" width="160" height="120" />
    <md3:MD3Badge count="3" style="position: absolute; top: 8px; right: 8px; left: auto; bottom: auto;" />
</md3:MD3Stack>
```

### 分割ペイン

`MD3Pane` の `pane` で配置先を指定します。`direction="Horizontal"` は左右、`Vertical` は上下の分割です。

```xml
<md3:MD3SplitPane direction="Horizontal" initial-ratio="0.3" min-first="120" min-second="240">
    <md3:MD3Pane pane="first">
        <md3:MD3Text text="一覧" />
    </md3:MD3Pane>
    <md3:MD3Pane pane="second">
        <md3:MD3Text text="詳細" />
    </md3:MD3Pane>
</md3:MD3SplitPane>
```

`MD3Pane` の宣言順は問いません。通常の子要素を直接置いた場合は最初の要素が空の First に入り、続く要素が Second に入ります。明確な区分が必要な画面では専用の `MD3Pane` を使用してください。

### タブ・セグメント・ナビゲーション・ステップ

簡単な一覧は `labels="概要|設定"` のように書けます。部品ごとに `name` や `class` を持たせる場合は、専用の子要素を記述します。

```xml
<md3:MD3TabBar name="tabs" selected-index="0">
    <md3:MD3Tab name="overview-tab" text="概要" />
    <md3:MD3Tab name="settings-tab" text="設定" />
</md3:MD3TabBar>
<md3:MD3SegmentedButton selected-index="1">
    <md3:MD3Segment label="小" />
    <md3:MD3Segment label="大" />
</md3:MD3SegmentedButton>
<md3:MD3NavDrawer selected-index="0">
    <md3:MD3NavDrawerItem icon="Home" label="ホーム" />
    <md3:MD3NavDrawerItem icon="Mail" label="受信箱" badge="3" />
</md3:MD3NavDrawer>
<md3:MD3Stepper current-step="1">
    <md3:MD3Step label="入力" />
    <md3:MD3Step label="確認" />
    <md3:MD3Step label="完了" />
</md3:MD3Stepper>
```

専用の子要素があると、`labels` などから生成された既定項目は置き換わります。親の `selected-index` / `current-step` が初期選択を決め、各子の `selected` より優先されます。`MD3NavBar` には `MD3NavBarItem`、`MD3NavRail` には `MD3NavRailItem` を使用します。これらの子要素はパネルへの接続時・レイアウト更新時に親の選択管理へ登録されます。

### テーブル

列には `MD3TableColumn`、行には `MD3TableRow` を使用します。ヘッダー文字列は `title`、列幅は `column-width` です。`name` は通常どおり要素の識別名として使えます。列幅 0 は残り幅への伸長を表します。

```xml
<md3:MD3DataTable name="files" selection-mode="Multi" height="240">
    <md3:MD3TableColumn title="名前" column-width="180" sortable="true" />
    <md3:MD3TableColumn title="サイズ" align="MiddleRight" sortable="true" />
    <md3:MD3TableRow cells="File A|120" />
    <md3:MD3TableRow cells="File B|40" />
</md3:MD3DataTable>
```

`sortable` は `MD3DataTable` の列で使用します。`selection-mode` は `None` / `Single` / `Multi` です。`MD3Table` では、文字列の代わりに任意の部品をセルとして入れられます。

```xml
<md3:MD3Table>
    <md3:MD3TableColumn title="項目" />
    <md3:MD3TableColumn title="操作" />
    <md3:MD3TableRow>
        <md3:MD3Text text="File A" />
        <md3:MD3Button name="open-file" text="開く" />
    </md3:MD3TableRow>
</md3:MD3Table>
```

テーブルの列・行はパネルへの接続時に構築されます。定義用の要素は表示されず、再接続しても列・行は重複しません。`MD3DataTable` の行データには `cells` の文字列形式を使ってください。

### コンテキストメニュー

```xml
<md3:MD3ContextMenu name="file-menu">
    <md3:MD3MenuItem text="開く" shortcut="Ctrl+O" />
    <md3:MD3MenuItem text="削除" />
</md3:MD3ContextMenu>
```

```csharp
var menu = rootVisualElement.Q<MD3ContextMenu>("file-menu");
menu.selected += index => Debug.Log("選択: " + index);
menu.ShowAt(anchor); // または menu.ShowAtPosition(rootVisualElement, x, y)
```

`items="開く|削除"` という短い一覧も使えます。メニューは `ShowAt` / `ShowAtPosition` を呼ぶまで表示されません。

## ダイアログ・シート・通知の表示

`MD3Dialog`、`MD3FullScreenDialog`、`MD3BottomSheet`、`MD3SideSheet`、`MD3Snackbar`、`MD3Tooltip` は UXML では `open="false"` が既定値です。宣言しただけでは画面を覆いません。参照を取得して `Show` / `ShowAt` を呼ぶと表示できます。`open="true"` は UI Builder 等で部品を静的にプレビューするための表示状態の指定です。配置の計算、Show のアニメーション、Snackbar の自動終了処理などの表示ライフサイクルは開始しません。実際の画面で開く処理には `Show` / `ShowAt` を使用してください。

```xml
<md3:MD3Dialog name="confirm" title="保存しますか？" message="内容を保存します。"
               confirm-label="保存" dismiss-label="戻る">
    <md3:MD3Checkbox name="remember" label="次回から確認しない" />
</md3:MD3Dialog>
<md3:MD3SideSheet name="details" title="詳細" modal="true">
    <md3:MD3Text text="補足情報" />
</md3:MD3SideSheet>
```

```csharp
var dialog = rootVisualElement.Q<MD3Dialog>("confirm");
dialog.confirmed += Save;
dialog.cancelled += () => Debug.Log("キャンセル");
dialog.dismissed += () => Debug.Log("閉じました");
dialog.Show(rootVisualElement);

var details = rootVisualElement.Q<MD3SideSheet>("details");
details.Show(rootVisualElement);
```

閉じる処理では要素が階層から取り外されるため、再表示するポップアップは C# のフィールドなどに参照を保持してください。`MD3Dialog` / 各シート / FullScreenDialog / Snackbar は `Dismiss()`、Tooltip は `Hide()`、ContextMenu は `Close()` で閉じます。FullScreenDialog・Banner・Snackbar・Tooltip のアクションは `actionClicked` イベントに登録できます。

## 一覧・アイコン・アセットの書式

一覧属性 (`labels`、`options`、`suggestions`、`icons`、`badges`、`items`、`cells`) は `|` 区切りです。文字としてのパイプは `\|`、バックスラッシュは `\\` でエスケープします。空文字列は空の一覧です。

```xml
<md3:MD3Dropdown label="候補" options="A\|B|C\\D|その他" selected-index="0" />
```

この例は `A|B`、`C\D`、`その他` の 3 項目です。XML の `&amp;`、`&lt;`、`&quot;` などのエスケープは別途必要です。`icons` / `badges` は対応する `labels` と同じ順番で記述します。

`icon`、`leading-icon`、`trailing-icon`、`nav-icon` などは `Save`、`MD3Icon.Save`、またはアイコンのグリフ文字を受け取ります。名前は `MD3Icon` の公開フィールド名を使います。`MD3Icon` 自体は静的ユーティリティで、UXML のタグではありません。

`texture`、`avatar-image`、`sprite`、`text-font`、`text-font-asset` は次の形式を受け取ります。

- `Assets/Images/Preview.png` などのプロジェクト内パス。
- `Packages/net.example.package/...` などのパッケージ内パス。
- アセットの GUID。
- UI Builder が生成する `project://database/Assets/...?...` 形式の URI。

実行時のネットワーク URL や OS の絶対パスは読み込みません。型が一致するアセットを指定してください。`MD3Image` は `sprite` が正常に読めた場合、`texture` よりそちらを優先します。テーマの `text-font` は `UnityEngine.Font`、`text-font-asset` は `UnityEngine.TextCore.Text.FontAsset` です。両方ある場合は FontAsset が優先されます。

## データ処理と C# API

イベント名や C# 式を文字列として UXML に書く方式ではありません。クリック、値変更、ソート、選択の処理は、`name` から取得した部品の通常の C# イベントに登録します。

`MD3VirtualList` は文字列用の UXML 部品で、`items`、`item-height`、`overscan` を指定できます。任意の型のデータや独自の行生成処理には既存の `MD3VirtualList<T>.SetData(data, bind, makeItem)` を使用します。FAB の `SetSpeedDial` のアクション、遅延取得、保存処理、アニメーションの呼び出しも C# API を使用します。`MD3Radio` / `MD3DialogRadio` は単独の選択部品なので、複数を排他的に選択させる処理は C# で関連付けます。

## コンポーネント別属性一覧

以下は共通属性に加えて指定できる属性です。`属性=値` は省略時の値を示し、`未指定` は省略時にオプションの表示や色の上書きを行わないことを表します。Enum は型名を付けず `Outlined`、`TitleMedium` のように記述します。

### テーマとレイアウト

| タグ | 属性と既定値 |
|---|---|
| `MD3ThemeScope` | `mode=Auto`、`seed-color=未指定`、`text-font=未指定`、`text-font-asset=未指定` |
| `MD3Row` | `gap=0`、`align-items=Center`、`justify-content=FlexStart`、`wrap=false` |
| `MD3Column` | `gap=0`、`align-items=Stretch`、`justify-content=FlexStart` |
| `MD3ScrollColumn` | `gap=0`、`content-padding=0` |
| `MD3Grid` | `grid-mode=FixedColumns`、`columns=2`、`gap=8`、`cell-width=120`、`min-cell-width=250` |
| `MD3Center` | 専用属性なし（共通属性を使用） |
| `MD3Constrained` | 共通 `max-width` で制約幅を変更（既定 640） |
| `MD3Stack` | 専用属性なし（共通属性を使用） |
| `MD3Spacer` | `size=0` |
| `MD3Divider` | `inset=0` |
| `MD3SplitPane` | `direction=Horizontal`、`initial-ratio=0.5`、`min-first=100`、`min-second=100` |
| `MD3Pane` | `pane=first` |

### 文字・画像・表示

| タグ | 属性と既定値 |
|---|---|
| `MD3Text` | `text=Text`、`text-style=Body`、`color=未指定` |
| `MD3SectionLabel` | `text=Section` |
| `MD3Tag` | `text=Tag` |
| `MD3Badge` | `text=未指定`、`count=0` |
| `MD3Avatar` | `initials=A`、`size=40` |
| `MD3ShapedAvatar` | `shape=Circle`、`size=80`、`rotation-speed=0`、`rotation-offset=0`、`texture=未指定`、`vertex-count=形状の既定値`、`inner-ratio=形状の既定値`、`roundness=形状の既定値` |
| `MD3Image` | `texture=未指定`、`sprite=未指定`、`fit=Cover` |
| `MD3Thumbnail` | `texture=未指定`、`size=64`、`label=未指定` |
| `MD3Card` | `title=Card`、`body=空文字列`、`card-style=Elevated` |
| `MD3ImageCard` | `title=Card`、`description=未指定`、`texture=未指定`、`image-height=140` |
| `MD3EmptyState` | `title=Empty`、`description=Nothing here yet`、`icon=未指定` |
| `MD3ListItem` | `headline=Item`、`supporting=未指定`、`avatar=未指定`、`trailing=未指定`、`avatar-image=未指定` |

### 操作と入力

| タグ | 属性と既定値 |
|---|---|
| `MD3Button` | `text=Button`、`button-style=Filled`、`icon=未指定`、`size=Medium`、`is-disabled=false`、`is-loading=false` |
| `MD3IconButton` | `icon=Star`、`icon-button-style=Standard`、`size=Medium`、`is-disabled=false`、`selected=false`、`is-toggle=false`、`selected-icon=Star`、`unselected-icon=Star`、`icon-color=未指定` |
| `MD3Fab` | `icon=Add`、`label=未指定`、`size=Standard`、`floating=false`、`bottom=16`、`right=16` |
| `MD3SplitButton` | `text=Action` |
| `MD3Checkbox` | `value=false`、`label=未指定`、`is-disabled=false` |
| `MD3Switch` | `value=false` |
| `MD3Radio` | `selected=false`、`label=未指定` |
| `MD3DialogRadio` | `label=Option`、`selected=false` |
| `MD3Chip` | `text=Chip`、`selected=false`、`closeable=false` |
| `MD3Slider` | `value=0`、`min=0`、`max=1`、`step=0` |
| `MD3TextField` | `label=Label`、`text-field-style=Outlined`、`leading-icon=未指定`、`trailing-icon=未指定`、`helper-text=未指定`、`max-length=0`、`multiline=false`、`placeholder=未指定`、`value=空文字列`、`has-error=false`、`error-text=未指定`、`border-width=未指定`、`border-radius=未指定`、`border-color=未指定`、`background-color=未指定`、`focus-border-color=未指定` |
| `MD3NumberField` | `label=Value`、`value=0`、`min=float.MinValue`、`max=float.MaxValue`、`step=1`、`int-mode=false` |
| `MD3SearchBar` | `placeholder=Search...`、`value=空文字列`、`suggestions=空文字列` |
| `MD3Dropdown` | `label=Label`、`options=Option 1\|Option 2`、`selected-index=0` |
| `MD3DatePicker` | `label=Date`、`value=今日` |

### グループとナビゲーション

| タグ | 属性と既定値 |
|---|---|
| `MD3Tab` | `text=Tab`、`selected=false` |
| `MD3TabBar` | `labels=Tab 1\|Tab 2`、`selected-index=0` |
| `MD3SegmentedButton` | `labels=A\|B\|C`、`selected-index=0` |
| `MD3Segment` | `label=空文字列` |
| `MD3Stepper` | `labels=Step 1\|Step 2\|Step 3`、`current-step=0` |
| `MD3Step` | `label=空文字列` |
| `MD3NavBarItem` | `icon=Home`、`label=Home`、`selected=false` |
| `MD3NavBar` | `labels=Home\|Starred`、`icons=Home\|Star`、`selected-index=0` |
| `MD3NavDrawerItem` | `icon=Home`、`label=Home`、`badge=0`、`selected=false` |
| `MD3NavDrawer` | `labels=Home\|Settings`、`icons=Home\|Settings`、`selected-index=0`、`badges=空文字列` |
| `MD3NavRailItem` | `icon=Home`、`label=Home`、`selected=false` |
| `MD3NavRail` | `labels=Home\|Settings`、`icons=Home\|Settings`、`selected-index=0` |
| `MD3Foldout` | `label=Foldout`、`expanded=false` |
| `MD3Toolbar` | 専用属性なし（共通属性を使用） |
| `MD3TopAppBar` | `title=Title`、`nav-icon=未指定` |

### テーブルとポップアップ

| タグ | 属性と既定値 |
|---|---|
| `MD3Table` | 専用属性なし（共通属性を使用） |
| `MD3DataTable` | `selection-mode=None` |
| `MD3TableColumn` | `title=空文字列`、`column-width=0`、`align=MiddleLeft`、`sortable=false` |
| `MD3TableRow` | `cells=空文字列` |
| `MD3MenuItem` | `text=Menu Item`、`shortcut=未指定` |
| `MD3ContextMenu` | `items=空文字列` |
| `MD3Banner` | `message=Information message.`、`icon=未指定`、`action-label=未指定` |
| `MD3Dialog` | `title=Dialog`、`message=Message`、`confirm-label=OK`、`dismiss-label=未指定`、`open=false` |
| `MD3FullScreenDialog` | `title=Full Screen Dialog`、`action-label=未指定`、`open=false` |
| `MD3BottomSheet` | `title=Bottom Sheet`、`modal=true`、`open=false` |
| `MD3SideSheet` | `title=Side Sheet`、`modal=true`、`open=false` |
| `MD3Snackbar` | `message=Message`、`action-label=未指定`、`open=false` |
| `MD3Tooltip` | `text=空文字列`、`rich=false`、`title=空文字列`、`description=空文字列`、`action-label=未指定`、`open=false` |
| `MD3VirtualList` | `item-height=48`、`overscan=2`、`items=空文字列` |

### 進捗・読み込み

| タグ | 属性と既定値 |
|---|---|
| `MD3CircularProgress` | `value=0`、`size=40`、`indeterminate=false`、`progress-style=Standard`、`stroke-width=0` |
| `MD3LinearProgress` | `value=0`、`indeterminate=false`、`progress-style=Standard`、`stroke-width=0` |
| `MD3Spinner` | `size=24` |
| `MD3Loading` | `loading-style=Expressive`、`size=48` |
| `MD3Skeleton` | `circle=false`。共通 `width` / `height` で変更（既定 200 × 16） |
| `MD3SuccessCheck` | `size=64`、`play-on-attach=false` |
| `MD3Ripple` | `local-x=0`、`local-y=0`、`max-radius=48`、`color=#FFFFFF` |

### Enum の主な選択肢と補足

| 属性 | 選択肢 |
|---|---|
| `button-style` | `Filled`, `Tonal`, `Outlined`, `Text` |
| ボタン・IconButton の `size` | `Small`, `Medium`, `Large` |
| FAB の `size` | `Standard`, `Small`, `Large` |
| `icon-button-style` | `Standard`, `Filled`, `Tonal`, `Outlined` |
| `card-style` | `Elevated`, `Filled`, `Outlined` |
| `text-field-style` | `Outlined`, `Filled`, `Plain` |
| `grid-mode` | `FixedColumns`, `FixedCellWidth`, `DynamicCellWidth` |
| `fit` | `Cover`, `Contain`, `Fill` |
| `selection-mode` | `None`, `Single`, `Multi` |
| `direction` | `Horizontal`, `Vertical` |
| `align-items` | `Auto`, `FlexStart`, `Center`, `FlexEnd`, `Stretch` |
| `justify-content` | `FlexStart`, `Center`, `FlexEnd`, `SpaceBetween`, `SpaceAround` |
| CircularProgress の `progress-style` | `Standard`, `Wavy`, `WavyFill` |
| LinearProgress の `progress-style` | `Standard`, `SineWave`, `TrackBar`, `TrackWave` |
| `loading-style` | `Expressive`, `ExpressiveRinged`, `BouncingDots`, `PulseRing`, `WaveBars`, `RotatingDots`, `SineWave`, `DnaHelix`, `Orbit`, `Ripple`, `TypingDots` |
| `shape` | `Circle`, `Star`, `Sakura`, `Heart`, `Hexagon`, `Diamond`, `Triangle`, `Pentagon`, `Octagon`, `Cross`, `Clover`, `Flower`, `Gear`, `Shield`, `Drop`, `Custom` |

`text-style` は `DisplayLarge` / `DisplayMedium` / `DisplaySmall`、`HeadlineLarge` / `HeadlineMedium` / `HeadlineSmall`、`TitleLarge` / `TitleMedium` / `TitleSmall`、`Body` / `BodySmall`、`LabelLarge` / `LabelMedium` / `LabelSmall` / `LabelAnnotation` です。旧 `LabelCaption` は互換用です。

`MD3Badge` は `text` と `count` を両方省略するとドット、`count` を指定すると数値、`text` を指定すると文字になります。両方ある場合は `text` が優先されます。`count` が 99 を超えると `99+` になります。

`MD3DatePicker.value` は `yyyy-MM-dd` 形式です。省略・空文字列・無効な日付は今日の日付になります。`MD3NumberField` の既定の範囲は `float.MinValue` から `float.MaxValue` です。進捗部品の `value` は 0〜1、`stroke-width="0"` は部品の既定の太さです。`MD3Ripple` は一時的な視覚効果で、パネル接続時に開始して完了後に階層から取り外されます。通常のクリック時には各部品が自動生成するため、手動宣言はプレビューや個別の演出向けです。`MD3SuccessCheck` は既定で自動再生せず、`play-on-attach="true"` または C# の再生 API を使います。

`MD3Animate`、`MD3Transition`、`MD3Layout`、`MD3Spacing`、`MD3Radius`、`MD3Icon`、`MD3Theme`、`MD3Overlay` などのユーティリティは UI 要素ではないためタグにはなりません。テーマの宣言には `MD3ThemeScope` を使用してください。
