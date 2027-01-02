using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 流程和畫面。規則在 Logic.cs，文字在 Resources/text.json
public class Main : MonoBehaviour
{
    [Serializable] public class Bac { public string id; public bool good; public string name; public string[] hints; public string note; }
    [Serializable] public class Page { public string title; public string body; }
    [Serializable] public class UiText { public string start, next, prev, skip, ok, confirm, retry, home, time, selected, rate; }
    [Serializable] public class Texts
    {
        public string chapter, title;
        public Bac[] bacteria;
        public string[] intro;
        public Page[] tutorial;
        public Page judge, success, fail;
        public UiText ui;
    }

    // ---------- 版面常數（1920×1080，左上原點） ----------
    static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);
    static readonly Vector2 SCREEN = new Vector2(1920, 1080);
    static readonly Vector2 BTN = new Vector2(380, 110);
    static readonly Rect MENU_CHAPTER = R(60, 250, 820, 80);
    static readonly Rect MENU_TITLE = R(40, 340, 860, 180);
    static readonly Rect MENU_START = R(260, 640, 420, 130);
    static readonly Rect INTRO_BOX = R(210, 800, 1500, 230);
    static readonly Rect INTRO_TEXT = R(280, 820, 1360, 160);
    static readonly Vector2 INTRO_ARROW = new Vector2(1640, 990);
    static readonly Rect TUT_PANEL = R(360, 140, 1200, 800);
    static readonly Rect TUT_TITLE = R(440, 200, 1040, 110);
    static readonly Rect TUT_BODY = R(480, 360, 960, 340);
    static readonly Rect TUT_PAGE = R(860, 710, 200, 40);
    static readonly Vector2 TUT_LEFT = new Vector2(440, 780);
    static readonly Vector2 TUT_RIGHT = new Vector2(1100, 780);
    static readonly Rect LAB_TITLE = R(40, 30, 700, 70);
    static readonly Vector2 NOTE_POS = new Vector2(40, 120);
    static readonly Vector2 NOTE_SIZE = new Vector2(460, 300);
    const float NOTE_STEP = 315;
    static readonly Vector2 NOTE_PAD = new Vector2(40, 34);
    const int NOTE_FONT = 40;
    static readonly Vector2 GRID_POS = new Vector2(540, 210);
    static readonly Vector2 CELL = new Vector2(215, 300);
    static readonly Vector2 CELL_STEP = new Vector2(225, 340);
    const float DISH_SIZE = 215;
    const float BAC_SIZE = 150;
    const float SIDE_X = 1470;
    static readonly Rect TIME_LABEL = R(1470, 50, 410, 50);
    static readonly Rect TIME_NUM = R(1470, 100, 410, 160);
    static readonly Rect SEL_LABEL = R(1470, 285, 410, 50);
    static readonly Vector2 SLOT_POS = new Vector2(1480, 350);
    const float SLOT_SIZE = 170;
    const float SLOT_STEP = 180;
    const float SLOT_BAC = 120;
    static readonly Rect CONFIRM = R(1480, 920, 400, 120);
    static readonly Rect JUDGE_TITLE = R(900, 220, 960, 120);
    static readonly Rect JUDGE_BODY = R(900, 350, 960, 140);
    static readonly Rect JUDGE_RATE = R(900, 500, 960, 160);
    static readonly Rect JUDGE_BAR = R(960, 740, 840, 48);
    static readonly Rect END_TITLE = R(360, 60, 1200, 140);
    static readonly Rect END_BODY = R(310, 200, 1300, 150);
    static readonly Rect SUCCESS_TITLE = R(40, 260, 680, 140);
    static readonly Rect SUCCESS_BODY = R(60, 430, 640, 250);
    static readonly Rect SUCCESS_HOME = R(190, 760, 380, 120);
    const float LAB_DIM = 0.35f;
    const float FAIL_DIM = 0.55f;
    const float CARD_Y = 370;
    static readonly Vector2 CARD_SIZE = new Vector2(460, 500);
    const float CARD_STEP = 500;
    static readonly Vector2 FAIL_RETRY = new Vector2(540, 920);
    static readonly Vector2 FAIL_HOME = new Vector2(1000, 920);

    // ---------- 顏色 ----------
    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static readonly Color C_BG = Hex("12343b");
    static readonly Color C_ACCENT = Hex("ffd166");
    static readonly Color C_PAPER = Hex("f6ecd2");
    static readonly Color C_INK = Hex("2a2420");
    static readonly Color C_DARK = Hex("0b1c20");
    static readonly Color C_TEAL = Hex("2f6f73");
    static readonly Color C_WARN = Hex("ff6b5a");
    static readonly Color C_GOOD = Hex("4fbf6a");

    static readonly string[] SOUNDS = { "click", "pick", "unpick", "tick", "judge", "success", "fail" };
    static readonly Dictionary<string, Color> BAC_FALLBACK = new Dictionary<string, Color> {
        { "orange", Hex("f08a3c") }, { "green", Hex("5cb85c") }, { "pink", Hex("ee8fb0") }, { "yellow", Hex("f2d13d") },
        { "blue", Hex("4a86d8") }, { "brown", Hex("8d6039") }, { "purple", Hex("8e5bc0") }, { "gray", Hex("8f969c") } };

    // 秒數（測試會改短）
    [NonSerialized] public float labSeconds = 60, judgeTime = 2.5f, fadeTime = 0.15f;

    [NonSerialized] public System.Random rng = Logic.MakeRng();
    public Texts text;
    public string screen { get; private set; } = "";
    public bool busy { get; private set; }
    public float timeLeft { get; private set; }
    public int tutorialPage { get; private set; }
    public int introIndex { get; private set; }
    public Logic.Round round { get; private set; }
    public int rate { get; private set; }
    public bool won { get; private set; }
    public readonly List<string> picked = new List<string>();
    public readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();

    bool labRunning;
    int lastTick;
    RectTransform root, page, slotLayer, flyLayer, barFill;
    Image overlay;
    Font regular, bold;
    readonly Dictionary<string, AudioSource> sfx = new Dictionary<string, AudioSource>();
    readonly Dictionary<string, GameObject> frames = new Dictionary<string, GameObject>();
    AudioSource bgm;
    Text timeNum, selLabel, introLabel;

    void Awake()
    {
        var json = Resources.Load<TextAsset>("text");
        text = JsonUtility.FromJson<Texts>(json.text);
        regular = LoadFont("fonts/NotoSansTC-Regular");
        bold = LoadFont("fonts/NotoSansTC-Bold");
        BuildCanvas();
        SetupAudio();
    }

    void Start() => ShowNow("menu");

    static Font LoadFont(string path)
    {
        var f = Resources.Load<Font>(path);
        return f ? f : Font.CreateDynamicFontFromOSFont("Microsoft JhengHei", 32);
    }

    void BuildCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = SCREEN;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // 固定 1920×1080 置中，超出的部分裁掉，其他比例留黑邊
        root = new GameObject("Root", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        root.SetParent(go.transform, false);
        root.sizeDelta = SCREEN;

        overlay = Img("Overlay", R(0, 0, 1920, 1080), root);
        overlay.color = new Color(C_DARK.r, C_DARK.g, C_DARK.b, 0);

        if (!EventSystem.current)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule))
                .GetComponent<EventSystem>().sendNavigationEvents = false;
    }

    void Update()
    {
        if (screen != "lab" || !labRunning) return;
        timeLeft = Mathf.Max(0, timeLeft - Time.deltaTime);
        UpdateTime();
        if (timeLeft <= 0) FinishLab();
    }

    // ---------- 換畫面 ----------
    public void Go(string target)
    {
        if (busy) return;
        StartCoroutine(Transition(target));
    }

    IEnumerator Transition(string target)
    {
        busy = true;
        labRunning = false;
        overlay.raycastTarget = true;
        yield return Fade(1);
        ShowNow(target);
        yield return Fade(0);
        overlay.raycastTarget = false;
        busy = false;
        if (screen == "lab") labRunning = true;
        else if (screen == "judge") StartCoroutine(RunJudge());
    }

    IEnumerator Fade(float alpha)
    {
        float from = overlay.color.a, dur = Mathf.Max(fadeTime, 0.001f);
        for (float t = 0; t < dur; )
        {
            yield return null;
            t += Time.deltaTime;
            var c = overlay.color;
            c.a = Mathf.Lerp(from, alpha, t / dur);
            overlay.color = c;
        }
    }

    void ShowNow(string target)
    {
        if (page)
        {
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
        }
        screen = target;
        labRunning = false;
        buttons.Clear();
        frames.Clear();
        page = Layer(root, "Page_" + target);
        overlay.transform.SetAsLastSibling();
        Background(target == "intro" ? "bg_memory" : "bg_" + target,
            target == "lab" ? LAB_DIM : target == "fail" ? FAIL_DIM : 0);
        if (target != "lab" && bgm.isPlaying) bgm.Stop();
        switch (target)
        {
            case "menu": BuildMenu(); break;
            case "intro": BuildIntro(); break;
            case "tutorial": BuildTutorial(); break;
            case "lab": BuildLab(); break;
            case "judge": BuildJudge(); break;
            case "success": BuildSuccess(); break;
            case "fail": BuildFail(); break;
        }
    }

    // ---------- 主頁面、開場、教學 ----------
    void BuildMenu()
    {
        Label(text.chapter, MENU_CHAPTER, 52, C_PAPER, true);
        Label(text.title, MENU_TITLE, 128, C_ACCENT, true);
        MakeButton("start", text.ui.start, MENU_START, true, () =>
        {
            introIndex = 0;
            Go("intro");
        });
    }

    void BuildIntro()
    {
        Panel(INTRO_BOX, C_PAPER);
        introLabel = Label(text.intro[introIndex], INTRO_TEXT, 44, C_INK);
        Img("Arrow", R(INTRO_ARROW.x - 18, INTRO_ARROW.y - 10, 36, 24), page).sprite = Shapes.Triangle(C_TEAL);
        var hit = Img("intro", R(0, 0, 1920, 1080), page);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        var b = hit.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(OnIntroClick);
        buttons["intro"] = b;
    }

    void OnIntroClick()
    {
        if (busy) return;
        Play("click");
        if (introIndex + 1 < text.intro.Length)
            SetText(introLabel, text.intro[++introIndex]);
        else
        {
            tutorialPage = 0;
            Go("tutorial");
        }
    }

    void BuildTutorial()
    {
        var t = text.tutorial[tutorialPage];
        Panel(TUT_PANEL, C_PAPER);
        Label(t.title, TUT_TITLE, 64, C_INK, true, false);
        Label(t.body, TUT_BODY, 42, C_INK);
        Label($"{tutorialPage + 1} / {text.tutorial.Length}", TUT_PAGE, 30, C_TEAL);
        var left = new Rect(TUT_LEFT, BTN);
        var right = new Rect(TUT_RIGHT, BTN);
        switch (tutorialPage)
        {
            case 0:
                MakeButton("skip", text.ui.skip, left, false, StartExperiment);
                MakeButton("next", text.ui.next, right, true, () => TurnPage(1));
                break;
            case 1:
                MakeButton("next", text.ui.next, right, true, () => TurnPage(1));
                break;
            case 2:
                MakeButton("prev", text.ui.prev, left, false, () => TurnPage(-1));
                MakeButton("ok", text.ui.ok, right, true, StartExperiment);
                break;
        }
    }

    void TurnPage(int step)
    {
        if (busy) return;
        tutorialPage += step;
        Go("tutorial");
    }

    // ---------- 實驗 ----------
    void StartExperiment()
    {
        if (!busy) Go("lab");
    }

    void BuildLab()
    {
        round = Logic.NewRound(rng);
        picked.Clear();
        timeLeft = labSeconds;
        lastTick = 0;
        Label(text.chapter + "　" + text.title, LAB_TITLE, 40, C_ACCENT, true, true, TextAnchor.MiddleLeft);
        for (int i = 0; i < Logic.PickCount; i++)
        {
            var r = new Rect(NOTE_POS + new Vector2(0, NOTE_STEP * i), NOTE_SIZE);
            if (!Picture("screens/note", r, page, false)) Panel(r, C_PAPER);
            var hint = Info(round.answer[i]).hints[round.hints[i]];
            Label(hint, new Rect(r.position + NOTE_PAD, r.size - NOTE_PAD * 2), NOTE_FONT, C_INK);
        }
        for (int i = 0; i < round.order.Length; i++) BuildCell(round.order[i], i);
        Label(text.ui.time, TIME_LABEL, 36, C_PAPER, true);
        timeNum = Label("", TIME_NUM, 130, C_ACCENT, true);
        selLabel = Label("", SEL_LABEL, 36, C_PAPER, true);
        slotLayer = Layer(page, "Slots");
        MakeButton("confirm", text.ui.confirm, CONFIRM, true, OnConfirm);
        flyLayer = Layer(page, "Fly");
        UpdateTime();
        RefreshPicks();
        if (bgm.clip) bgm.Play();
    }

    static Vector2 CellPos(int i) => GRID_POS + new Vector2(CELL_STEP.x * (i % 4), CELL_STEP.y * (i / 4));

    void BuildCell(string id, int index)
    {
        // 軸心在中央，滑過時從中心放大
        var hit = Img("dish_" + id, new Rect(CellPos(index), CELL), page);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        var rt = hit.rectTransform;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition += new Vector2(CELL.x / 2, -CELL.y / 2);
        var b = hit.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        hit.gameObject.AddComponent<HoverScale>();
        var frame = Panel(new Rect(Vector2.zero, CELL), new Color(C_ACCENT.r, C_ACCENT.g, C_ACCENT.b, 0.22f), rt, C_ACCENT, 8);
        frames[id] = frame.gameObject;
        frame.gameObject.SetActive(false);
        var dish = R(0, 0, DISH_SIZE, DISH_SIZE);
        if (!Picture("screens/dish", dish, rt))
            Panel(R(8, 8, DISH_SIZE - 16, DISH_SIZE - 16), Hex("cfe8e6"), rt, C_DARK, 6, 100);
        float pad = (DISH_SIZE - BAC_SIZE) / 2;
        Bacterium(id, R(pad, pad, BAC_SIZE, BAC_SIZE), rt);
        Label(Info(id).name, R(0, DISH_SIZE + 14, CELL.x, 54), 32, Color.white, true, true, TextAnchor.MiddleCenter, rt);
        b.onClick.AddListener(() => OnDish(id));
        buttons["dish_" + id] = b;
    }

    static Vector2 SlotBacPos(int i) => SLOT_POS + new Vector2(0, SLOT_STEP * i) + Vector2.one * (SLOT_SIZE - SLOT_BAC) / 2;

    void OnDish(string id)
    {
        if (busy || screen != "lab") return;
        var dishPos = CellPos(Array.IndexOf(round.order, id)) + Vector2.one * (DISH_SIZE - BAC_SIZE) / 2;
        var big = Vector2.one * BAC_SIZE;
        var small = Vector2.one * SLOT_BAC;
        if (picked.Contains(id))
        {
            var from = SlotBacPos(picked.IndexOf(id));
            picked.Remove(id);
            Play("unpick");
            RefreshPicks();
            StartCoroutine(Fly(id, new Rect(from, small), new Rect(dishPos, big), false));
        }
        else if (picked.Count < Logic.PickCount)
        {
            picked.Add(id);
            Play("pick");
            RefreshPicks();
            StartCoroutine(Fly(id, new Rect(dishPos, big), new Rect(SlotBacPos(picked.Count - 1), small), true));
        }
        else
            StartCoroutine(ShakeSlots());
    }

    IEnumerator Fly(string id, Rect from, Rect to, bool reveal)
    {
        var node = Bacterium(id, from, flyLayer);
        var target = reveal ? slotLayer.Find("bac_" + id) : null;
        if (target) target.gameObject.SetActive(false);
        for (float t = 0; t < 0.22f && node; )
        {
            yield return null;
            t += Time.deltaTime;
            if (!node) break;
            float k = Mathf.Clamp01(t / 0.22f);
            var p = Vector2.Lerp(from.position, to.position, Mathf.Sin(k * Mathf.PI / 2));
            node.anchoredPosition = new Vector2(p.x, -p.y);
            node.localScale = Vector3.one * Mathf.Lerp(1, to.width / from.width, k);
        }
        if (target) target.gameObject.SetActive(true);
        if (node) Destroy(node.gameObject);
    }

    IEnumerator ShakeSlots()
    {
        var layer = slotLayer;
        float prev = 0;
        foreach (var x in new[] { 14f, -14f, 9f, -9f, 0f })
        {
            for (float t = 0; t < 0.05f; )
            {
                yield return null;
                if (!layer) yield break;
                t += Time.deltaTime;
                layer.anchoredPosition = new Vector2(Mathf.Lerp(prev, x, t / 0.05f), 0);
            }
            prev = x;
        }
    }

    void RefreshPicks()
    {
        Clear(slotLayer);
        Clear(flyLayer);
        for (int i = 0; i < Logic.PickCount; i++)
        {
            var r = R(SLOT_POS.x, SLOT_POS.y + SLOT_STEP * i, SLOT_SIZE, SLOT_SIZE);
            if (!Picture("screens/slot", r, slotLayer))
                Panel(R(r.x + 6, r.y + 6, r.width - 12, r.height - 12), new Color(C_DARK.r, C_DARK.g, C_DARK.b, 0.6f), slotLayer, C_TEAL, 6, 40);
            if (i >= picked.Count) continue;
            var id = picked[i];
            var p = SlotBacPos(i);
            Bacterium(id, R(p.x, p.y, SLOT_BAC, SLOT_BAC), slotLayer).name = "bac_" + id;
            Label(Info(id).name, R(SIDE_X + SLOT_SIZE + 24, r.y, 220, SLOT_SIZE), 34, Color.white, true, true, TextAnchor.MiddleLeft, slotLayer);
        }
        foreach (var f in frames) f.Value.SetActive(picked.Contains(f.Key));
        selLabel.text = $"{text.ui.selected} {picked.Count}/{Logic.PickCount}";
        SetEnabled(buttons["confirm"], picked.Count >= Logic.PickCount);
    }

    static void Clear(RectTransform layer)
    {
        foreach (Transform c in layer)
        {
            c.gameObject.SetActive(false);
            c.name = "old";
            Destroy(c.gameObject);
        }
    }

    void UpdateTime()
    {
        int sec = Mathf.CeilToInt(timeLeft);
        timeNum.text = sec.ToString();
        bool warn = sec <= 10;
        timeNum.color = warn ? C_WARN : C_ACCENT;
        if (warn && labRunning && sec > 0 && sec != lastTick)
        {
            lastTick = sec;
            Play("tick");
        }
    }

    void OnConfirm()
    {
        if (busy || screen != "lab" || picked.Count < Logic.PickCount) return;
        Play("click");
        FinishLab();
    }

    void FinishLab()
    {
        labRunning = false;
        rate = Logic.SuccessRate(Logic.CountCorrect(round.answer, picked));
        won = Logic.Roll(rate, rng); // 結果現在就定了，判定畫面只是表演
        if (rate > 0 && rate < 100) Go("judge");
        else Go(won ? "success" : "fail");
    }

    // ---------- 判定、結果 ----------
    void BuildJudge()
    {
        Label(text.judge.title, JUDGE_TITLE, 84, C_ACCENT, true);
        Label(text.judge.body, JUDGE_BODY, 40, C_PAPER);
        Label($"{text.ui.rate} {rate}%", JUDGE_RATE, 110, Color.white, true);
        Panel(JUDGE_BAR, C_DARK, page, C_DARK, 6, 20);
        barFill = Panel(JUDGE_BAR, C_ACCENT, page, C_DARK, 6, 20).rectTransform;
        barFill.gameObject.SetActive(false);
    }

    IEnumerator RunJudge()
    {
        Play("judge");
        for (float t = 0; t < judgeTime; )
        {
            yield return null;
            t += Time.deltaTime;
            barFill.gameObject.SetActive(true);
            barFill.sizeDelta = new Vector2(Mathf.Max(42, JUDGE_BAR.width * Mathf.Clamp01(t / judgeTime)), JUDGE_BAR.height);
        }
        Go(won ? "success" : "fail");
    }

    void BuildSuccess()
    {
        Label(text.success.title, SUCCESS_TITLE, 100, C_ACCENT, true);
        Label(text.success.body, SUCCESS_BODY, 44, Color.white);
        MakeButton("continueStory", "繼續劇情", SUCCESS_HOME, true, OnContinueStory);
        Play("success");
    }

    void OnContinueStory()
    {
        if (!busy) UnityEngine.SceneManagement.SceneManager.LoadScene("2");
    }

    void BuildFail()
    {
        Label(text.fail.title, END_TITLE, 100, C_WARN, true);
        Label(text.fail.body, END_BODY, 44, Color.white);
        float x = (SCREEN.x - (CARD_STEP * picked.Count - (CARD_STEP - CARD_SIZE.x))) / 2;
        for (int i = 0; i < picked.Count; i++)
        {
            var id = picked[i];
            var info = Info(id);
            var at = new Vector2(x + CARD_STEP * i, CARD_Y);
            bool right = Array.IndexOf(round.answer, id) >= 0;
            Panel(new Rect(at, CARD_SIZE), C_PAPER);
            Bacterium(id, R(at.x + 130, at.y + 30, 200, 200), page);
            var mark = R(at.x + 350, at.y + 30, 80, 80);
            Panel(mark, right ? C_GOOD : C_WARN, page, C_DARK, 6, 40);
            Img("Mark", mark, page).sprite = Shapes.Mark(right);
            Label(info.name, R(at.x + 20, at.y + 250, 420, 60), 40, C_INK, true, false);
            if (!info.good) Label(info.note, R(at.x + 36, at.y + 330, 388, 150), 32, C_INK);
        }
        MakeButton("retry", text.ui.retry, new Rect(FAIL_RETRY, BTN), true, StartExperiment);
        MakeButton("home", text.ui.home, new Rect(FAIL_HOME, BTN), false, OnHome);
        Play("fail");
    }

    void OnHome()
    {
        if (!busy) Go("menu");
    }

    // ---------- 共用元件 ----------
    public Bac Info(string id)
    {
        foreach (var b in text.bacteria)
            if (b.id == id) return b;
        return new Bac { id = id, name = id, hints = new[] { "", "", "" }, note = "" };
    }

    static void Place(RectTransform rt, Rect r, Transform parent)
    {
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(r.x, -r.y);
        rt.sizeDelta = r.size;
    }

    static RectTransform Layer(Transform parent, string name)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        Place(rt, new Rect(Vector2.zero, SCREEN), parent);
        return rt;
    }

    static Image Img(string name, Rect r, Transform parent)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Place(img.rectTransform, r, parent);
        img.raycastTarget = false;
        return img;
    }

    void Background(string file, float dim)
    {
        var r = new Rect(Vector2.zero, SCREEN);
        Img("Base", r, page).color = C_BG;
        var sprite = Resources.Load<Sprite>("screens/" + file);
        if (sprite)
        {
        // 等比放大到蓋滿
            var size = sprite.rect.size * Mathf.Max(SCREEN.x / sprite.rect.width, SCREEN.y / sprite.rect.height);
            Img(file, new Rect((SCREEN - size) / 2, size), page).sprite = sprite;
        }
        if (dim > 0) Img("Dim", r, page).color = new Color(C_DARK.r, C_DARK.g, C_DARK.b, dim);
    }

    // 有圖就放上去，缺檔回傳 null
    static Image Picture(string path, Rect r, Transform parent, bool keepAspect = true)
    {
        var sprite = Resources.Load<Sprite>(path);
        if (!sprite) return null;
        var img = Img(path, r, parent);
        img.sprite = sprite;
        img.preserveAspect = keepAspect;
        return img;
    }

    RectTransform Bacterium(string id, Rect r, Transform parent)
    {
        var img = Picture("bacteria/" + id, r, parent);
        if (!img) img = Panel(r, BAC_FALLBACK[id], parent, C_DARK, 6, (int)(r.width / 2));
        return img.rectTransform;
    }

    Image Panel(Rect r, Color bg, Transform parent = null, Color? border = null, int width = 8, int radius = 28)
    {
        var img = Img("Panel", r, parent ? parent : page);
        img.sprite = Shapes.Box(bg, border ?? C_DARK, width, radius);
        img.type = Image.Type.Sliced;
        return img;
    }

    // outline：直接壓在背景上的字加深色描邊
    Text Label(string content, Rect r, int size, Color color, bool isBold = false, bool outline = true,
        TextAnchor align = TextAnchor.MiddleCenter, Transform parent = null)
    {
        var t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        Place(t.rectTransform, r, parent ? parent : page);
        t.font = isBold ? bold : regular;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        SetText(t, content);
        if (outline && color != C_INK) t.gameObject.AddComponent<TextStroke>().color = C_DARK;
        return t;
    }

    // uGUI 不會避頭點：行首是標點時，把前一個字一起換到下一行
    static void SetText(Text t, string content)
    {
        for (int tries = 0; tries < 5; tries++)
        {
            t.text = content;
            var gen = t.cachedTextGenerator;
            gen.Populate(content, t.GetGenerationSettings(t.rectTransform.rect.size));
            int at = -1;
            foreach (var line in gen.lines)
            {
                int i = line.startCharIdx;
                if (i > 1 && i < content.Length && "。，、；：！？」）".IndexOf(content[i]) >= 0 && content[i - 1] != '\n')
                {
                    at = i - 1;
                    break;
                }
            }
            if (at < 0) return;
            content = content.Insert(at, "\n");
        }
        t.text = content;
    }

    void MakeButton(string key, string caption, Rect r, bool primary, UnityAction action)
    {
        var bg = primary ? C_ACCENT : C_TEAL;
        var img = Panel(r, bg, page, C_DARK, 8, 28);
        img.name = key;
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = Shapes.Box(Color.Lerp(bg, Color.white, 0.15f), C_DARK, 8, 28),
            pressedSprite = Shapes.Box(Color.Lerp(bg, Color.black, 0.15f), C_DARK, 8, 28),
            disabledSprite = Shapes.Box(Hex("5d6b6e"), C_DARK, 8, 28),
        };
        Label(caption, new Rect(Vector2.zero, r.size), 46, primary ? C_INK : C_PAPER, true, false, TextAnchor.MiddleCenter, img.transform);
        // 「開始實驗」在 OnConfirm 裡自己出聲
        if (key != "confirm") b.onClick.AddListener(() => { if (!busy) Play("click"); });
        b.onClick.AddListener(action);
        buttons[key] = b;
    }

    void SetEnabled(Button b, bool on)
    {
        b.interactable = on;
        b.GetComponentInChildren<Text>().color = on ? C_INK : Hex("b9c2c3");
    }

    // ---------- 聲音 ----------
    AudioSource Source(string name)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.clip = Resources.Load<AudioClip>("audio/" + name);
        return s;
    }

    void SetupAudio()
    {
        foreach (var n in SOUNDS) sfx[n] = Source(n);
        bgm = Source("bgm_lab");
        bgm.loop = true;
        bgm.volume = 0.5f; // -6 dB
    }

    void Play(string n)
    {
        if (sfx[n].clip) sfx[n].Play();
    }
}
