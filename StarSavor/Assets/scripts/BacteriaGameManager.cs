using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class BacteriaGameManager : MonoBehaviour
{
    [Header("關卡題目設定（輸入 0~7 的細菌編號）")]
    public int[] fixedTargetBacteria = new int[3] { 0, 1, 2 }; // 0:粉、1:橘、2:黃、3:綠、4:藍、5:紫、6:咖啡、7:灰

    [Header("UI 元件綁定")]
    public Button[] bacteriaButtons;      // 依序放入 8 個細菌按鈕 (Bacteria_0 ~ 7)
    public Button taskHintButton;         // 左上角的「任務提示」按鈕
    public GameObject taskHintPanel;      // 白底彈窗物件（「任務提示框」）
    public Text introStoryText;           // 上方背景文字（「需要一些熱情」）
    public Text targetHintText;           // 彈窗內的文字（「題目提示文字」）
    public Button synthesizeButton;       // 右邊的「確定」按鈕 (SynthesizeButton)
    public Text synthesizeButtonText;     // 「確定」按鈕底下的 Text 子物件
    public Text resultText;               // 下方結果提示文字（「合成結果文字」）

    [Header("白光外框設定")]
    public Color glowOutlineColor = Color.white;
    public float outlineThickness = 8f;

    [Header("滑鼠懸停放大設定")]
    public float hoverScale = 1.15f;
    public float selectedScale = 1.08f;

    // 8 種細菌的純特徵形容詞（不含顏色，依序對應 0~7）
    private readonly string[] bacteriaNames = new string[]
    {
        "是誰的百褶裙帶",     // 0 (粉)
        "有著海葵的觸角",     // 1 (橘)
        "疊疊點點像石頭堆",   // 2 (黃)
        "包覆秘密的盔甲",     // 3 (綠)
        "炸開的水滴",         // 4 (藍)
        "神經但又不神經",     // 5 (紫)
        "一節一節",           // 6 (咖啡)
        "長毛的盔甲"          // 7 (灰)
    };

    private List<int> selectedBacteria = new List<int>();
    private List<Outline> buttonOutlines = new List<Outline>();
    private int hoveredBacteriaID = -1;
    private bool isHintPanelOpen = false;

    void Start()
    {
        for (int i = 0; i < bacteriaButtons.Length; i++)
        {
            int index = i;
            bacteriaButtons[i].onClick.AddListener(() => OnBacteriaClicked(index));

            Outline outline = bacteriaButtons[i].GetComponent<Outline>();
            if (outline == null)
            {
                outline = bacteriaButtons[i].gameObject.AddComponent<Outline>();
            }
            outline.effectColor = glowOutlineColor;
            outline.effectDistance = new Vector2(outlineThickness, outlineThickness);
            outline.enabled = false;
            buttonOutlines.Add(outline);

            AddHoverEvents(bacteriaButtons[i].gameObject, index);
        }

        if (taskHintButton != null)
        {
            taskHintButton.onClick.AddListener(OpenTaskHintPanel);
        }
        synthesizeButton.onClick.AddListener(OnRightButtonClicked);

        InitializeScene();
    }

    void InitializeScene()
    {
        selectedBacteria.Clear();

        if (introStoryText != null)
        {
            introStoryText.text = "為了守護世界的和平 我希望創造一個有熱心 對待世界有熱情 充滿好奇心的人";
        }

        // 只使用純特徵形容詞組合題目提示
        string b1 = bacteriaNames[Mathf.Clamp(fixedTargetBacteria[0], 0, 7)];
        string b2 = bacteriaNames[Mathf.Clamp(fixedTargetBacteria[1], 0, 7)];
        string b3 = bacteriaNames[Mathf.Clamp(fixedTargetBacteria[2], 0, 7)];
        if (targetHintText != null)
        {
            targetHintText.text = $"為了創造所期盼的人格特質，也許你需要{b1}、{b2}、{b3}";
        }

        CloseTaskHintPanel();
        if (resultText != null)
        {
            resultText.text = "請選出 3 種符合條件的細菌（已選 0 / 3）";
        }
    }

    public void OpenTaskHintPanel()
    {
        isHintPanelOpen = true;
        if (taskHintPanel != null)
        {
            taskHintPanel.SetActive(true);
        }

        if (synthesizeButtonText != null)
        {
            synthesizeButtonText.text = "我已知悉";
        }

        synthesizeButton.interactable = true;
    }

    public void CloseTaskHintPanel()
    {
        isHintPanelOpen = false;
        if (taskHintPanel != null)
        {
            taskHintPanel.SetActive(false);
        }

        if (synthesizeButtonText != null)
        {
            synthesizeButtonText.text = "確定";
        }

        UpdateSelectionVisuals();
    }

    void OnRightButtonClicked()
    {
        if (isHintPanelOpen)
        {
            CloseTaskHintPanel();
        }
        else
        {
            OnSynthesizeClicked();
        }
    }

    void AddHoverEvents(GameObject buttonObj, int index)
    {
        EventTrigger trigger = buttonObj.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = buttonObj.AddComponent<EventTrigger>();
        }

        EventTrigger.Entry enterEntry = new EventTrigger.Entry();
        enterEntry.eventID = EventTriggerType.PointerEnter;
        enterEntry.callback.AddListener((data) => { OnBacteriaHoverEnter(index); });
        trigger.triggers.Add(enterEntry);

        EventTrigger.Entry exitEntry = new EventTrigger.Entry();
        exitEntry.eventID = EventTriggerType.PointerExit;
        exitEntry.callback.AddListener((data) => { OnBacteriaHoverExit(index); });
        trigger.triggers.Add(exitEntry);
    }

    void OnBacteriaHoverEnter(int bacteriaID)
    {
        if (isHintPanelOpen) return;
        hoveredBacteriaID = bacteriaID;
        UpdateSelectionVisuals();
    }

    void OnBacteriaHoverExit(int bacteriaID)
    {
        if (hoveredBacteriaID == bacteriaID)
        {
            hoveredBacteriaID = -1;
        }
        UpdateSelectionVisuals();
    }

    void OnBacteriaClicked(int bacteriaID)
    {
        if (isHintPanelOpen) return;

        if (selectedBacteria.Contains(bacteriaID))
        {
            selectedBacteria.Remove(bacteriaID);
        }
        else
        {
            if (selectedBacteria.Count < 3)
            {
                selectedBacteria.Add(bacteriaID);
            }
            else
            {
                resultText.text = "最多只能選擇 3 種細菌！請先取消其中一個再選。";
                return;
            }
        }

        resultText.text = $"目前已選取 {selectedBacteria.Count} / 3 種細菌";
        UpdateSelectionVisuals();
    }

    void UpdateSelectionVisuals()
    {
        for (int i = 0; i < bacteriaButtons.Length; i++)
        {
            bool isSelected = selectedBacteria.Contains(i);
            bool isHovered = (hoveredBacteriaID == i);

            float targetScale = 1f;
            if (isHovered)
            {
                targetScale = hoverScale;
            }
            else if (isSelected)
            {
                targetScale = selectedScale;
            }

            bacteriaButtons[i].transform.localScale = Vector3.one * targetScale;
            bacteriaButtons[i].image.color = Color.white;

            if (i < buttonOutlines.Count)
            {
                buttonOutlines[i].enabled = isSelected;
            }
        }

        if (!isHintPanelOpen)
        {
            synthesizeButton.interactable = (selectedBacteria.Count == 3);
        }
    }

    void OnSynthesizeClicked()
    {
        if (selectedBacteria.Count != 3) return;

        List<int> targetList = new List<int>(fixedTargetBacteria);
        int matchCount = 0;
        List<string> wrongNames = new List<string>();

        foreach (int id in selectedBacteria)
        {
            if (targetList.Contains(id))
            {
                matchCount++;
            }
            else
            {
                wrongNames.Add(bacteriaNames[id]);
            }
        }

        float passChance = 0f;
        switch (matchCount)
        {
            case 3: passChance = 100f; break;
            case 2: passChance = 50f; break;
            case 1: passChance = 25f; break;
            case 0: passChance = 0f; break;
        }

        float roll = Random.Range(0f, 100f);
        bool isSuccess = (passChance > 0f) && (roll <= passChance);

        if (isSuccess)
        {
            resultText.text = "合成成功！通關！";
            // TODO: 在這裡加入通關後的切換場景或顯示面板邏輯
        }
        else
        {
            string wrongText = "";
            if (wrongNames.Count == 3)
            {
                wrongText = $"{wrongNames[0]}、{wrongNames[1]}和{wrongNames[2]}";
            }
            else if (wrongNames.Count == 2)
            {
                wrongText = $"{wrongNames[0]}和{wrongNames[1]}";
            }
            else if (wrongNames.Count == 1)
            {
                wrongText = wrongNames[0];
            }

            resultText.text = $"糟糕，您選擇了{wrongText}，點開任務提示看看需要哪三個細菌吧";

            selectedBacteria.Clear();
            UpdateSelectionVisuals();
        }
    }
}
