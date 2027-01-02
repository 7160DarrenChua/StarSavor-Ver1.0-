using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using System.Collections.Generic;

// 每個編號場景讀取同名的故事文字。
public class Main1 : MonoBehaviour
{
    [Tooltip("勾選後，故事結束時交由其他系統接手，完成後呼叫 ContinueStory。")]
    public bool waitForExternal;
    public UnityEvent onStoryFinished;
    readonly List<string[]> lines = new List<string[]>();
    int chapter, index;
    Canvas canvas;
    RectTransform root;
    Image bg, character;
    Text nameText, bodyText, hint;
    GameObject box, click;
    Font font;
    bool finished;
    static AudioSource dialogueAudio;
    AudioClip clickSound;

    void Start()
    {
        if (!dialogueAudio)
        {
            var audioObject = new GameObject("Story Audio");
            DontDestroyOnLoad(audioObject);
            dialogueAudio = audioObject.AddComponent<AudioSource>();
            dialogueAudio.playOnAwake = false;
            dialogueAudio.spatialBlend = 0;
        }
        clickSound = Resources.Load<AudioClip>("audio/click");
        if (!int.TryParse(SceneManager.GetActiveScene().name, out chapter)) chapter = 1;
        var story = Resources.Load<TextAsset>("Story/Chapters/" + chapter);
        if (!story) { Debug.LogError("找不到故事場景文字：" + chapter); return; }
        string background = "";
        foreach (string raw in story.text.TrimStart('\uFEFF').Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            if (line[0] == '@') { background = line.Substring(1); continue; }
            int split = line.IndexOf('|');
            if (split < 0) continue;
            string who = line.Substring(0, split);
            string portrait = PortraitFor(who);
            if (who != "旁白" && string.IsNullOrEmpty(portrait)) continue;
            lines.Add(new[] { who, line.Substring(split+1).Replace("\\n", "\n"), background, portrait });
        }
        font = Resources.Load<Font>("fonts/NotoSansTC-Regular");
        if (!font) font = Font.CreateDynamicFontFromOSFont("Microsoft JhengHei", 32);
        var go = new GameObject("Story Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        root = (RectTransform)go.transform;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = .5f;
        if (!EventSystem.current) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        bg = ImageAt("Background",root,Vector2.zero,Vector2.one,Color.black);
        character = ImageAt("Character",root,new Vector2(-.10f,0),new Vector2(.46f,.78f),Color.white);
        character.rectTransform.localScale = new Vector3(1.25f,1.25f,1);
        character.preserveAspect = true;
        var panel = ImageAt("Dialogue box",root,new Vector2(.04f,.035f),new Vector2(.96f,.29f),new Color(.025f,.055f,.10f,.95f));
        box = panel.gameObject;
        nameText = TextAt(box.transform,new Vector2(.025f,.73f),new Vector2(.9f,.98f),38,new Color(.55f,.86f,1));
        bodyText = TextAt(box.transform,new Vector2(.025f,.12f),new Vector2(.97f,.73f),36,Color.white);
        hint = TextAt(box.transform,new Vector2(.70f,0),new Vector2(.97f,.14f),22,new Color(.65f,.85f,1));
        hint.alignment = TextAnchor.MiddleRight;
        click = new GameObject("Advance",typeof(RectTransform),typeof(Image),typeof(Button));
        click.transform.SetParent(root,false);
        Stretch((RectTransform)click.transform,Vector2.zero,Vector2.one);
        click.GetComponent<Image>().color = Color.clear;
        var button = click.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(Advance);
        Show();
    }

    static string PortraitFor(string who)
    {
        if (who == "阿翊" || who.Contains("自白")) return "阿翊";
        if (who.StartsWith("克萊茵")) return "克萊茵";
        if (who == "顧絲長官") return "顧絲";
        return "";
    }

    static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin=min; rt.anchorMax=max; rt.offsetMin=rt.offsetMax=Vector2.zero;
    }

    static Image ImageAt(string label, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var go=new GameObject(label,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        Stretch((RectTransform)go.transform,min,max);
        var img=go.GetComponent<Image>(); img.color=color; img.raycastTarget=false;
        return img;
    }

    Text TextAt(Transform parent, Vector2 min, Vector2 max, int size, Color color)
    {
        var go=new GameObject("Text",typeof(RectTransform),typeof(Text));
        go.transform.SetParent(parent,false);
        Stretch((RectTransform)go.transform,min,max);
        size = Mathf.RoundToInt(size * 1.15f);
        var t=go.GetComponent<Text>(); t.font=font; t.fontSize=size; t.color=color;
        t.alignment=TextAnchor.MiddleLeft; t.raycastTarget=false;
        t.resizeTextForBestFit=true; t.resizeTextMinSize=size-7; t.resizeTextMaxSize=size;
        t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Truncate;
        return t;
    }

    void Show()
    {
        if (index >= lines.Count)
        {
            finished=true;
            box.SetActive(false);
            click.SetActive(false);
            onStoryFinished?.Invoke();
            if (!waitForExternal && chapter < 12) ContinueStory();
            return;
        }
        var line=lines[index];
        bg.sprite=Resources.Load<Sprite>("image/"+line[2]);
        bg.color=bg.sprite ? Color.white : Color.black;
        character.sprite=string.IsNullOrEmpty(line[3]) ? null : Resources.Load<Sprite>("image/"+line[3]);
        character.enabled=character.sprite != null;
        character.color = line[0] == "克萊茵靈魂" ? new Color(1,1,1,.7f) : Color.white;
        nameText.text=line[0]; bodyText.text=line[1]; hint.text="點擊繼續  ▶";
    }

    public void Advance()
    {
        if (finished) return;
        if (clickSound) dialogueAudio.PlayOneShot(clickSound);
        index++; Show();
    }

    // 飛行系統完成後也可呼叫此方法接續下一段。
    public void ContinueStory()
    {
        if (chapter == 1) SceneManager.LoadScene("Main");
        else if (chapter < 12) SceneManager.LoadScene((chapter+1).ToString());
        else if (click) click.SetActive(false);
    }

    void Update()
    {
        if (!finished && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) Advance();
    }

    void OnDestroy() { if (canvas) Destroy(canvas.gameObject); }
}
