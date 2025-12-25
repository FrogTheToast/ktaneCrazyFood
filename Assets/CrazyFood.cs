using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using KModkit;
using wawa.Schemas;

public class CrazyFood : MonoBehaviour {

    public class FoodItem
    {
        public int Stage;
        public string ID;
        public string Name;
        public int Syl;
        public int Beats;
        public bool Swap; 
        
        public FoodItem(int stage, string id, string name, int syl, int beats, bool swap)
        {
            Stage = stage;
            ID = id;
            Name = name;
            Syl = syl;
            Beats = beats;
            Swap = swap;
        }
    }
    List<FoodItem> AllFoods = new List<FoodItem>();
    Dictionary<int, List<List<FoodItem>>> FoodStages = new Dictionary<int, List<List<FoodItem>>>();
    List<List<FoodItem>> Answer = new List<List<FoodItem>>();

    public KMAudio Audio;
    public AudioClip[] Clips;
    Dictionary<string, int> ClipDict = new Dictionary<string, int>();
    public AudioSource maud;
    public AudioSource saud;
    public KMBombInfo bombInf;
    public KMBombModule Module;
    public KMSelectable moduleSelect;
    public KMModSettings modSettings;
    public class ModSettingsJSON {
        public int FlashingLights = 1;
        public bool AnswerReroll = true;
        public bool Checkpoints = false;
        public bool Strikes = true;
    }

    public TextAsset CrazyText;

    public KMSelectable StartButton;
    public KMSelectable[] numInp;
    public GameObject Nums;
    public SpriteRenderer Main;
    public SpriteRenderer SpriteDisplay;

    public Sprite[] everyItem;
    Dictionary<string, List<Sprite>> SpriteDict = new Dictionary<string, List<Sprite>>();
    
    public Sprite[] OceanSpr;
    public Sprite[] LoadSpr;
    public Sprite[] ShutOffSpr;
    public Sprite[] Colors;
    public Sprite[] Correct;
    Dictionary<string, int> ColorDict = new Dictionary<string, int>();
    public Sprite SEITAN;
    public Sprite SEITANhurt;
    public Sprite SEITANdead;
    public Sprite READY;
    public Sprite NULL;

    public TextMesh TimerText;
    public TextMesh SpriteText;
    public TextMesh InpText;

    public GameObject AnimationFrames;
    public GameObject EXPLOSIVES;
    public Sprite[] ExplosionSpr;
    Dictionary<string, Transform> FrameDict = new Dictionary<string, Transform>();

    string userAnswer = "000"; FoodItem answer;
    int stage = 1; int flashSetting = 1; bool ansRerollSetting = true; bool strikeSetting = true; bool checkpointSetting = false;

    static int moduleIdCounter = 1;
    int moduleId;
    private bool moduleSolved = false;

    bool load = false; bool ocean = false; bool shutoff = false; bool explode = false; bool anim = false; bool satan = false;
    bool moduleActive = false; bool reset = false; bool time = true;

    void Awake() {
        moduleId = moduleIdCounter++;
        //SpriteText.text = "FIRSTLINE<br>SECOND";
        foreach (var spr in everyItem) {
            try { SpriteDict.Add(spr.name.Substring(0, 3), new List<Sprite> { spr } ); }
            catch { SpriteDict[spr.name.Substring(0, 3)].Add(spr); } }

        int i = 0;
        foreach (var fra in AnimationFrames.GetComponentsInChildren<Transform>()) {
            if (fra.gameObject.name[0] != '.') { FrameDict.Add(fra.gameObject.name, fra); } }
        foreach (var aud in Clips) { ClipDict.Add(Clips[i].name, i); i++; } i = 0;
        foreach (var col in Colors) { ColorDict.Add(Colors[i].name, i); i++; } i = 0;

        StartButton.gameObject.transform.position = FrameDict["startDISABLED"].transform.position;
        Nums.gameObject.transform.position = FrameDict["numDISABLED"].transform.position; 

        using (StringReader reader = new StringReader(CrazyText.text))
        {
            string line;
            int stage = 1;
            var curList = new List<FoodItem>();
            var stageList = new List<List<FoodItem>>();
            while ((line = reader.ReadLine()) != null) {
                if (!line.Contains(".")) {
                    // Stage|ID|Name|Syllables|Bool
                    var parts = line.Substring(2, line.Length - 2).Split('|');
                    foreach (var thingy in parts){
                        var item = new FoodItem(
                            stage,
                            line.Substring(0, 2) + i.ToString(),
                            thingy.Substring(2),
                            (int)char.GetNumericValue(thingy[0]),
                            (int)char.GetNumericValue(thingy[1]),
                            false);
                        AllFoods.Add(item);
                        curList.Add(item);
                        i++;
                    }
                    stageList.Add(new List<FoodItem>(curList)); curList.Clear();
                    i = 0;
                }
                else {
                    FoodStages.Add(stage, new List<List<FoodItem>>(stageList)); stageList.Clear();
                    stage++;
                }
            }
        }
        AnswerGen();

        moduleSelect.OnFocus += delegate () { if (!moduleActive && !moduleSolved) { Load(); } };
        moduleSelect.OnDefocus += delegate () {
            if (!moduleActive) {
                load = ocean = false;
                maud.Stop();
                Shutoff();
            }
            else if (reset) {
                moduleActive = false;
                reset = false;
            }
        };
        StartButton.OnInteract += delegate () {
            moduleActive = true;
            ocean = false; maud.Stop(); Nothing(); Satan();
            return false;
        };
        var ch = new List<KMSelectable> { StartButton };

        foreach (var inp in numInp)
        {
            ch.Add(inp);
            inp.OnInteract += delegate ()
            {
                userAnswer += inp.name; userAnswer = userAnswer.Substring(1, 3); 
                try { InpText.text = userAnswer + ": " + AllFoods.Find(x => x.ID == userAnswer).Name;
                    if (userAnswer == "343") { Sprite(userAnswer, 3); }
                    else if (userAnswer == "351") { Sprite(userAnswer, 4); }
                    else { Sprite(userAnswer, 0); } }
                catch {
                    if (userAnswer == "666") {
                        SpriteDisplay.sprite = SEITAN;
                        InpText.text = userAnswer;
                    }
                    else {
                        SpriteDisplay.sprite = NULL;
                        InpText.text = userAnswer + ": TOO CRAZY!";
                    } }
                InpText.text = InpText.text.Replace("\\n", "\n");

                if (answer.ID == userAnswer) {
                    time = false; Nothing(); InpText.color = Color.green;
                    StartCoroutine(CorrectAnim());
                } else { if (userAnswer != "666") { InpText.color = Color.white; } else { InpText.color = Color.red; }  }
                return false;
            };
        }

        ch.Add(Main.gameObject.GetComponent<KMSelectable>());
        moduleSelect.Children = ch.ToArray(); moduleSelect.UpdateChildrenProperly();


    }

    void Start () {
        flashSetting = JsonConvert.DeserializeObject<ModSettingsJSON>(modSettings.Settings).FlashingLights;
        ansRerollSetting = JsonConvert.DeserializeObject<ModSettingsJSON>(modSettings.Settings).AnswerReroll;
        checkpointSetting = JsonConvert.DeserializeObject<ModSettingsJSON>(modSettings.Settings).Checkpoints;
        strikeSetting = JsonConvert.DeserializeObject<ModSettingsJSON>(modSettings.Settings).Strikes;
        
        if (flashSetting < 0) { flashSetting = 0; }
        if (flashSetting > 2) { flashSetting = 2; }
    }
    void AnswerGen() {
        Answer.Clear(); answer = null;
        for (int stg = 1; stg < 6; stg++) {
            var curList = new List<FoodItem>(FoodStages[stg].PickRandom());
            foreach (var f in curList) { f.Swap = false; }
            curList.PickRandom().Swap = true;
            Answer.Add(curList);
        }
        foreach (var thingy in Answer) {
            string guh = "Stage " + thingy[0].Stage + ": ";
            foreach (var thi in thingy) {
                if (thi.Swap == true) { guh += thi.Name + ": " + thi.ID + ", "; }
            }
            Debug.LogFormat("[Crazy Food #{0}] {1}", moduleId, guh);
        }
    }
    void GameHandle(int stge)
    {
        StartCoroutine(DisplaySprite(true, stge));
    }


    FoodItem LocateNew(FoodItem swapped) {
        return AllFoods.Where(
            x => x.Syl == swapped.Syl
            //&& x.Beats == swapped.Beats 
            && x.Stage != swapped.Stage).PickRandom(); ;
    }

    List<string> f1 = new List<string> { "white", "red" };
    List<string> f2 = new List<string> { "blue", "green" };
    IEnumerator HandleAnimation(string ID, char a, float t)
    {
        anim = true; int i = 0;
        switch (a) // 0 flash   1 increment   2 one-two-one   3 merge   4 spin   5 reaper  6 throw-spin    7 pot pie   8   throw
        {
            case '0':
                if (flashSetting > 0) {
                    while (anim) {
                        Sprite(ID, i % SpriteDict[ID].Count); i++;
                        yield return new WaitForSeconds(0.05f);
                    } }
                break;
            case '1':
                float tim1 = t / (SpriteDict[ID].Count() + 1);
                for (int i2 = 0; i2 < SpriteDict[ID].Count; i2++) {
                    Sprite(ID, i2 % SpriteDict[ID].Count);
                    yield return new WaitForSeconds(tim1);
                }
                break;
            case '2':
                float tim2 = t / 3;
                Sprite(ID, 0); yield return new WaitForSeconds(tim2);
                Sprite(ID, 1); yield return new WaitForSeconds(tim2);
                Sprite(ID, 0); yield return new WaitForSeconds(tim2);
                break;
            case '4':
                float tim3 = t / 8;
                for (int i2 = 0; i2 < 8; i2++) {
                    Frame("n" + i2.ToString());
                    yield return new WaitForSeconds(tim3);
                }
                break;
            case '5':
                float tim4 = t / 4;
                Sprite(ID, 0); yield return new WaitForSeconds(tim4 * 2);
                if (flashSetting > 0) {
                    while (anim) {
                        Sprite(ID, (i % 2) + 1); i++;
                        yield return new WaitForSeconds(0.05f); }
                } else { Sprite(ID, 1); }
                break;
            case '7':
                float tim5 = t / 4; tim5 *= 3; tim5 /= 8;
                for (int i2 = 0; i2 < 8; i2++){
                    Frame("n" + i2.ToString());
                    yield return new WaitForSeconds(tim5);
                } Frame("n0"); Sprite(ID, 1);
                break;
        }
        
    }
    IEnumerator DisplaySprite(bool can, int stge){

        var foodList = Answer[stge - 1];
        var frameTime = new List<float>();

        float toBeats = 0f;
        foreach (var f in foodList) { toBeats += f.Beats; } //Debug.Log("old beats: " + toBeats * 0.225f);

        float toTime = ((toBeats * 0.225f) > 2.1f) ? ((toBeats * 0.225f) > 2.9f) ? 3f : 2.25f : 1.5f; //Debug.Log("total time: " + toTime);
        float foodTime = toTime - (foodList.Count * 8 * 0.01f);
        foreach (var f in foodList) { frameTime.Add(f.Beats / toBeats * foodTime); }

        TimerText.text = ""; int o = 0; int i = 0;
        foreach (FoodItem food in foodList) {

            // checks if food will be swapped
            var Food = (food.Swap == true) ? LocateNew(food) : food;
            if (food.Swap == true) { answer = food; }
            //char type = (SpriteDict[Food.ID].Count > 1) ? SpriteDict[Food.ID][0].name[4] : 'n';

            // selects animation to run
            var frames = new List<string>();
            string l = (Rand(0, 1) == 0) ? "h" : "v";
            for (int i2 = 0; i2 < 9; i2++) { frames.Add(l + i2.ToString()); }
            if (Rand(0, 1) == 1) { frames.Reverse(); }

            foreach (string fr in frames){
                Sprite(Food.ID, 0); Frame(fr);
                if (fr.Contains("4"))
                {
                    if (flashSetting == 2) { Col(f1[o % 2]); SpriteText.color = (o % 2 == 0) ? Color.red : Color.white; o++; }
                    else { Col("white"); SpriteText.color = Color.red; }
                    SpriteText.text = Food.Name; SpriteText.text = SpriteText.text.Replace("\\n", "\n");

                    if (SpriteDict[Food.ID].Count > 1) {
                        StartCoroutine(HandleAnimation(Food.ID, SpriteDict[Food.ID][0].name[4], frameTime[i])); }

                    for (int sy = 0; sy < Food.Syl; sy++) {
                        if (sy != Food.Syl - 1) { Saud("beep_noteC"); } else { Saud("beep_noteA"); }
                        yield return new WaitForSeconds(frameTime[i] / Food.Syl);
                    }
                    anim = false;

                }
                else { SpriteText.text = ""; yield return new WaitForSeconds(0.01f); }
            } //Debug.Log(frameTime[i]);
            i++;

        }
        SpriteDisplay.sprite = NULL;
        StartCoroutine(Timer());
        Inp();


    }
    
    IEnumerator ShutoffAnim() {
        Nothing(); SpriteDisplay.sprite = null; Saud("shutdown"); int i = 0;
        while (shutoff) {
            Main.sprite = ShutOffSpr[i]; i++;
            yield return new WaitForSeconds(0.01f);
            if (i == 10) { Col("black"); shutoff = false; }
        }
        
    }
    IEnumerator OceanAnim() {
        Maud("ocean"); Menu(); OceanSpr.Shuffle(); int i = 0;
        while (ocean) {
            Main.sprite = OceanSpr[i % 10]; i++;
            yield return new WaitForSeconds(1f);
        } 
    }
    IEnumerator LoadAnim() {
        int i = 0;
        while (load) {
            Main.sprite = LoadSpr[i]; i++;
            yield return new WaitForSeconds(0.05f);
            if (i == 15) { Ocean(); load = false; }
        } 

        
    }
    IEnumerator SatanR() {
        SpriteDisplay.sprite = SEITAN; 
        for (int g = 0; g < 5; g++) {
            Frame("S" + g.ToString());
            yield return new WaitForSeconds(0.015f);
        } Saud("laugh");

        int i = 0;
        switch (flashSetting) {
            case 0:
                Col("red");
                yield return new WaitForSeconds(2f);
                StartCoroutine(SatanShrink());
                yield return new WaitForSeconds(0.5f);
                break;
            case 1:
                while (i < 4) {
                    Col(f1[i % 2]); i++;
                    if (i == 4) { StartCoroutine(SatanShrink()); }
                    yield return new WaitForSeconds(0.6f);
                }
                break;
            case 2:
                while (i < 65) {
                    Col(f2[i % 2]); i++;
                    if (i == 55) { StartCoroutine(SatanShrink()); }
                    yield return new WaitForSeconds(0.03f);
                }
                break;
        } i = 3; SpriteDisplay.sprite = READY;

        Col("red");
        for (int g = 1; g < 5; g++) {
            Frame("R" + g.ToString());
            yield return new WaitForSeconds(0.02f);
        } Saud("ready"); Maud("basicloop");

        TimerText.text = i.ToString(); if (flashSetting == 2) { Col("blue"); }
        yield return new WaitForSeconds(0.75f); i--;
        TimerText.text = i.ToString(); if (flashSetting == 2) { Col("red"); }
        yield return new WaitForSeconds(0.75f); i--;
        TimerText.text = i.ToString(); if (flashSetting == 2) { Col("blue"); }
        yield return new WaitForSeconds(0.75f); i--;
        TimerText.text = i.ToString(); if (flashSetting == 2) { Col("red"); }
        for (int g = 4; g > 0; g--) {
            Frame("R" + g.ToString());
            yield return new WaitForSeconds(0.02f);
        } SpriteDisplay.sprite = null; yield return new WaitForSeconds(0.68f); TimerText.text = "";
        GameHandle(stage);
    }
    IEnumerator SatanShrink() {
        for (int g = 5; g < 10; g++){
            Frame("S" + g.ToString());
            yield return new WaitForSeconds(0.02f);
        } SpriteDisplay.sprite = null;
    }

    IEnumerator EXPLOSIONS() {
        foreach (var ex in EXPLOSIVES.GetComponentsInChildren<SpriteRenderer>()) {
            StartCoroutine(Explode(ex));
            yield return new WaitForSeconds(0.3f); }
        explode = true; satan = false;
    }
    IEnumerator Explode(SpriteRenderer spec) {
        spec.GetComponent<AudioSource>().Play(); 
        foreach (var ex in ExplosionSpr){
            spec.sprite = ex;
            if (explode) { explode = false; break; }
            yield return new WaitForSeconds(0.05f); }
        spec.sprite = null;
    }
    IEnumerator SatanHurt()
    {
        satan = true; int i = 0; SpriteDisplay.sprite = SEITANhurt;
        var woah = new List<string> { "SH0", "SH1", "SH2", "SH3", "SH4", }; woah.Shuffle();
        int i2 = 0; int t = 4; bool shrink = false;

        TimerText.gameObject.transform.position = FrameDict["betweenTime"].transform.position;
        TimerText.gameObject.transform.localScale = FrameDict["betweenTime"].transform.localScale;
        TimerText.color = Color.white;

        StartCoroutine(EXPLOSIONS());
        while (satan) {
            //Debug.Log(i + " " + i2);
            switch (flashSetting) {
                case 0: Col("red"); break;
                case 1: i2 = (i % 10 == 0) ? i2 + 1 : i2; Col(f1[i2 % 2]); break;
                case 2: Col(f2[i % 2]); break; }

            if (i % 10 == 0) { t--; TimerText.text = t.ToString();
                if (t != -1) { Saud("time1"); }
                else { Saud("time2"); shrink = true; StartCoroutine(SatanShrink()); } }

            if (!shrink) { Frame(woah[i % 5]); } i++;
            if (i % 5 == 0) { woah.Shuffle(); } 
            yield return new WaitForSeconds(0.05f);
        }

        TimerText.gameObject.transform.position = FrameDict["beforeTime"].transform.position;
        TimerText.gameObject.transform.localScale = FrameDict["beforeTime"].transform.localScale;
        TimerText.text = ""; stage++;
        Maud("basicloop");
        GameHandle(stage);
    }
    IEnumerator SolveAnim()
    {
        satan = true; int i = 1; SpriteDisplay.sprite = SEITANdead;
        var woah = new List<string> { "SH0", "SH1", "SH2", "SH3", "SH4", }; woah.Shuffle();
        int i2 = 0; bool shrink = false;

        Maud("death_SATAN");
        StartCoroutine(EXPLOSIONS());
        while (satan)
        {
            //Debug.Log(i + " " + i2);
            switch (flashSetting)
            {
                case 0: Col("green"); break;
                case 1: i2 = (i % 10 == 0) ? i2 + 1 : i2; Col(f2[i2 % 2]); break;
                case 2: Col(f2[i % 2]); break;
            }
            if (!shrink) { Frame(woah[i % 5]); } i++;
            if (i % 5 == 0) { woah.Shuffle(); }
            yield return new WaitForSeconds(0.05f);
        }
        maud.Stop(); Col("green");
        yield return new WaitForSeconds(.5f);
        Col("black");

        TimerText.gameObject.transform.position = FrameDict["endTime"].transform.position;
        TimerText.gameObject.transform.localScale = FrameDict["endTime"].transform.localScale;
        TimerText.color = Color.green; TimerText.text = ":3"; Saud("time2");

        //Shutoff();
    }

    IEnumerator CorrectAnim()
    {
        maud.Stop(); Saud("correct"); 
        if (stage == 5) {
            moduleSolved = true;
            GetComponent<KMBombModule>().HandlePass();
        }
        foreach (var fr in Correct) {
            Main.sprite = fr;
            yield return new WaitForSeconds(0.1f);
        } Col("black"); yield return new WaitForSeconds(0.1f);

        if (!moduleSolved) { StartCoroutine(SatanHurt()); }
        else { StartCoroutine(SolveAnim()); }
        InpText.text = "";
    }
    IEnumerator IncorrectAnim()
    {
        


        //maud.loop = false; Maud("death"); Saud("death_you");
        //yield return new WaitForSeconds(2f);
        //maud.loop = true;

        string info = "OUT OF TIME!!! ";
        if (ansRerollSetting) { info += " FOOD LISTS REROLLED! "; }
        if (strikeSetting) { GetComponent<KMBombModule>().HandleStrike(); info += " STRIKE GIVEN! "; } else { info += " NO STRIKE GIVEN! "; }
        Debug.LogFormat("[Crazy Food #{0}] {1}", moduleId, info);
        if (ansRerollSetting) { AnswerGen(); }
        if (!checkpointSetting) { stage = 1; }
        
        Shutoff(); reset = true; 
        yield return new WaitForSeconds(0.01f);
    }
    IEnumerator Timer()
    {
        //Debug.Log("dhuuiasdh");
        float  t = 10f; var cols = new List<Color> { Color.red, Color.white }; int i = 0; time = true;
        while (t > 0 && time) {
            t -= 0.01f;
            
            int tl = (int)Math.Floor(t);
            if (flashSetting == 2) {
                i = (UnityEngine.Random.Range(0f, 1f) > 0.900f) ? i + 1 : i;
                TimerText.color = cols[i % 2];
                if (tl % 2 == 0) {
                    foreach (var inp in numInp) {
                        inp.gameObject.GetComponent<TextMesh>().color = 
                            (UnityEngine.Random.Range(0f, 1f) > 0.5f) ? Color.red : Color.white; } } }

            TimerText.text = (t - UnityEngine.Random.Range(0, t - tl)).ToString(); //Debug.Log(t.ToString());
            if (flashSetting < 2) { TimerText.text = ((int)Math.Ceiling(t)).ToString(); }
            if (t < 3) { TimerText.color = Color.red; }
            yield return new WaitForSeconds(0.01f);

        } //".0##"
        if (!time) {
            TimerText.text = "YIPPEE!!!!!!";
            yield return new WaitForSeconds(1f); }
        else {
            maud.Stop(); Saud("failure");
            //TimerText.text = "uh oh...";
            Nothing(); TimerText.color = Color.red;
            SpriteDisplay.sprite = null; InpText.text = "";
            yield return new WaitForSeconds(.85f);
            StartCoroutine(IncorrectAnim()); }
        TimerText.text = ""; TimerText.color = Color.white;
    }

    void Nothing() {
        StartButton.gameObject.transform.position = FrameDict["startDISABLED"].transform.position;
        Nums.gameObject.transform.position = FrameDict["numDISABLED"].transform.position;
    }
    void Menu() {
        StartButton.gameObject.transform.position = FrameDict["startENABLED"].transform.position;
        Nums.gameObject.transform.position = FrameDict["numDISABLED"].transform.position;
    }
    void Inp() {
        StartButton.gameObject.transform.position = FrameDict["startDISABLED"].transform.position;
        Nums.gameObject.transform.position = FrameDict["numENABLED"].transform.position;

        Frame("INPUT"); Col("black");
    }

    int Rand(int a, int b) { return UnityEngine.Random.Range(a, b + 1); }
    void Frame(string fra)
    {
        SpriteDisplay.gameObject.transform.position = FrameDict[fra].transform.position;
        SpriteDisplay.gameObject.transform.localScale = FrameDict[fra].transform.localScale;
        SpriteDisplay.gameObject.transform.rotation = FrameDict[fra].transform.rotation;
    }
    void Sprite(string sprID, int index)
    {
        SpriteDisplay.sprite = SpriteDict[sprID][index];
    }
    void Maud(string ad)
    {
        maud.clip = Clips[ClipDict[ad]]; maud.Play();
    }
    void Saud(string ad)
    {
        saud.clip = Clips[ClipDict[ad]]; saud.Play();
    }
    void Col(string col)
    {
        Main.sprite = Colors[ColorDict[col]];
    }

    void Load() { load = true; StartCoroutine(LoadAnim()); }
    void Ocean() { ocean = true; StartCoroutine(OceanAnim()); }
    void Shutoff() { shutoff = true; StartCoroutine(ShutoffAnim()); }
    void Satan() { Nothing(); satan = true; StartCoroutine(SatanR()); }

    private static Dictionary<string, object>[] TweaksEditorSettings = new Dictionary<string, object>[]
        {
            new Dictionary<string, object>
            {
                ["Filename"] = "frogCrazyFood-settings.json",
                ["Name"] = "Crazy Food",
                ["Listings"] = new List<Dictionary<string, object>> {
                    new Dictionary<string, object>
                    {
                        ["Key"] = "FlashingLights",
                        ["Text"] = "Flashing Lights",
                        ["Description"] = "0 - No flashing. 1 - Minimal flashing. " +
                        "2 - This will hurt your eyes but it looks really cool and I like it and you should do this one but not if your sensitive to flashing lights.",
                    },
                    new Dictionary<string, object>
                    {
                        ["Key"] = "AnswerReroll",
                        ["Text"] = "Answer Reroll",
                        ["Description"] = "Reroll for a new answer upon failure?",
                    },
                    new Dictionary<string, object>
                    {
                        ["Key"] = "Checkpoints",
                        ["Text"] = "Checkpoints",
                        ["Description"] = "Reset to first stage upon failure?",
                    },
                    new Dictionary<string, object>
                    {
                        ["Key"] = "Strikes",
                        ["Text"] = "Strikes",
                        ["Description"] = "Incur a strike upon failure?",
                    }
                }
            }
        };

    // Twitch Plays handling by BCMGF1137/19#5398
#pragma warning disable 414
    private readonly string TwitchHelpMessage = @"!{0} start // !{0} begin [Starts the module.]
!{0} input ### [Inputs digits (0-9) when the module has started. YOU ONLY GET UP TO THREE DIGITS PER COMMAND!]";
#pragma warning restore 414
    IEnumerator ProcessTwitchCommand(string command)
    {
        yield return null;
        command = command.ToLowerInvariant();
        string[] parameters = command.Split(' ');

        if (command == "start" || command == "begin") // Start the module.
        {
            if (moduleActive) // No need to start if it's not already active.
            {
                yield return "sendtochaterror The module has already been started!";
            }
            else
            {
                moduleSelect.OnDefocus();
                moduleSelect.OnFocus(); // Reveal the ocean first.
                yield return new WaitForSeconds(1f);
                StartButton.OnInteract();
            }
        }
        else if (command == "input")
        {
            yield return "sendtochaterror There are no specified digits! Please specify at least one digit.";
        }
        else if (parameters.Length == 2 && parameters[0] == "input") // Input the number
        {
            string input = parameters[1];

            // Handle invalid inputs
            if (!moduleActive || answer == null)
            {
                yield return "sendtochaterror The module needs to be started before digits can be inputted!";
                moduleSelect.OnDefocus();
            }
            else if (input.Length > 3) // Is the input more than 3 characters?
            {
                yield return "sendtochaterror Too many numbers inputted! Please only input at most three digits per command.";
            }
            else if (input.Any(x => !"0123456789".Contains(x))) // Are there any illegal characters?
            {
                char c = input.First(x => !"0123456789".Contains(x));
                yield return "sendtochaterror The character " + c + " is not a digit!";
            }
            else // Input is clear. Parse all integers.
            {
                int[] numbers = input.Select(x => "0123456789".IndexOf(x)).ToArray();
                
                foreach (int x in numbers)
                {
                    numInp[x].OnInteract();
                    yield return new WaitForSeconds(0.1f);
                }
            }
        }
        else yield return "sendtochaterror That command doesn't exist!";
    }
}