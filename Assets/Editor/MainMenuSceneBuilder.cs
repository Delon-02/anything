using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.IO;
using UnityEditor.Animations;


public static class MainMenuSceneBuilder
{
    [MenuItem("The Little Matcha Bakery/Create Main Menu Scene")]
    public static void Create()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var canvasGO = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1672, 941);
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/MainMenu/Background/MainMenu_Background.png");
        var bg = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero; bgRect.offsetMax = Vector2.zero;
        var bgImage = bg.GetComponent<Image>();
        bgImage.sprite = bgSprite; bgImage.preserveAspect = true; bgImage.raycastTarget = false;

        var manager = new GameObject("MainMenuManager");
        var controller = manager.AddComponent<MainMenuController>();
        var pointerManager = manager.AddComponent<MenuPointerController>();

        var pointerGO = new GameObject("SelectionPointer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pointerGO.transform.SetParent(canvasGO.transform, false);
        var pointerImage = pointerGO.GetComponent<Image>();
        pointerImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/MainMenu/Pointer/White_Selection_Pointer.png");
        pointerImage.preserveAspect = true; pointerImage.raycastTarget = false;
        var pointerRect = pointerGO.GetComponent<RectTransform>();
        pointerRect.sizeDelta = new Vector2(48,48);
        pointerManager.SetPrivate("pointer", pointerRect);
        pointerManager.SetPrivate("canvas", canvas);

        string[] names = { "New Game", "Continue", "Settings", "Exit" };
        string[] ids = { "NewGame", "Continue", "Settings", "Exit" };
        float[] ys = { -14.5f, -101.5f, -192.5f, -279.5f };
        Button[] buttons = new Button[4];
        for (int i=0;i<4;i++)
        {
            var go = new GameObject(ids[i]+"Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(MenuButtonMotion), typeof(MenuPointerTarget));
            go.transform.SetParent(canvasGO.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f,0.5f);
            rt.pivot = new Vector2(0.5f,0.5f);
            rt.anchoredPosition = new Vector2(0, ys[i]);
            rt.sizeDelta = new Vector2(350,88);
            var image = go.GetComponent<Image>();
            image.color = new Color(1,1,1,0);
            image.raycastTarget = true;
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            buttons[i] = button;
            var target = go.GetComponent<MenuPointerTarget>();
            target.SetPrivate("pointerController", pointerManager);
        }

        var panel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(canvasGO.transform, false);
        var pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f,0.5f);
        pr.sizeDelta = new Vector2(560,360);
        panel.GetComponent<Image>().color = new Color(0.18f,0.14f,0.10f,0.96f);
        var title = CreateText(panel.transform,"SETTINGS",new Vector2(0,120),32);
        var music = CreateText(panel.transform,"Music Volume",new Vector2(-120,45),20);
        var sfx = CreateText(panel.transform,"SFX Volume",new Vector2(-120,-35),20);
        var musicSlider = CreateSlider(panel.transform,new Vector2(100,45));
        var sfxSlider = CreateSlider(panel.transform,new Vector2(100,-35));
        var close = CreateButton(panel.transform,"CLOSE",new Vector2(0,-125),new Vector2(170,52));
        close.onClick.AddListener(()=>panel.SetActive(false));
        panel.SetActive(false);

        controller.SetPrivate("settingsPanel",panel);
        controller.SetPrivate("continueButton",buttons[1]);
        buttons[0].onClick.AddListener(controller.NewGame);
        buttons[1].onClick.AddListener(controller.ContinueGame);
        buttons[2].onClick.AddListener(controller.OpenSettings);
        buttons[3].onClick.AddListener(controller.ExitGame);

        var settings = new GameObject("SettingsAudioEvents");
        musicSlider.onValueChanged.AddListener(controller.SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(controller.SetSFXVolume);

        EditorSceneManager.SaveScene(scene,"Assets/MainMenu_Test.unity");
        Debug.Log("MainMenu_Test.unity dibuat. Tambahkan scene gameplay ke Build Settings dan hubungkan Firebase save callback.");
    }

    private static Text CreateText(Transform parent,string text,Vector2 pos,int size)
    {
        var go = new GameObject(text,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
        go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>(); rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(400,50);
        var t=go.GetComponent<Text>(); t.text=text; t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize=size; t.alignment=TextAnchor.MiddleCenter; t.color=new Color(0.96f,0.88f,0.72f);
        return t;
    }

    private static Slider CreateSlider(Transform parent,Vector2 pos)
    {
        var go=new GameObject("Slider",typeof(RectTransform),typeof(Slider));
        go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>(); rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(220,24);
        var background=CreateImage(go.transform,"Background",new Color(0.28f,0.22f,0.16f,1f));
        Stretch(background.GetComponent<RectTransform>());
        var fillArea=new GameObject("Fill Area",typeof(RectTransform));
        fillArea.transform.SetParent(go.transform,false);
        var far=fillArea.GetComponent<RectTransform>();
        far.anchorMin=new Vector2(0,0.25f); far.anchorMax=new Vector2(1,0.75f);
        far.offsetMin=new Vector2(4,0); far.offsetMax=new Vector2(-4,0);
        var fill=CreateImage(fillArea.transform,"Fill",new Color(0.55f,0.72f,0.38f,1f));
        Stretch(fill.GetComponent<RectTransform>());
        var handleArea=new GameObject("Handle Slide Area",typeof(RectTransform));
        handleArea.transform.SetParent(go.transform,false);
        var har=handleArea.GetComponent<RectTransform>();
        har.anchorMin=Vector2.zero; har.anchorMax=Vector2.one;
        har.offsetMin=new Vector2(10,0); har.offsetMax=new Vector2(-10,0);
        var handle=CreateImage(handleArea.transform,"Handle",new Color(0.96f,0.83f,0.60f,1f));
        var hr=handle.GetComponent<RectTransform>();
        hr.sizeDelta=new Vector2(18,28);
        var s=go.GetComponent<Slider>();
        s.fillRect=fill.GetComponent<RectTransform>();
        s.handleRect=hr;
        s.targetGraphic=handle.GetComponent<Image>();
        s.minValue=0; s.maxValue=1; s.value=1;
        return s;
    }

    private static GameObject CreateImage(Transform parent,string name,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        go.transform.SetParent(parent,false);
        go.GetComponent<Image>().color=color;
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
        rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero;
    }

    private static Button CreateButton(Transform parent,string label,Vector2 pos,Vector2 size)
    {
        var go=new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
        go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>(); rt.anchoredPosition=pos; rt.sizeDelta=size;
        go.GetComponent<Image>().color=new Color(0.78f,0.58f,0.34f,1);
        var b=go.GetComponent<Button>();
        CreateText(go.transform,label,Vector2.zero,20);
        return b;
    }
}

public static class MenuReflectionHelper
{
    public static void SetPrivate(this Component component,string field,object value)
    {
        var f=component.GetType().GetField(field,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        if(f!=null) f.SetValue(component,value);
    }
}
