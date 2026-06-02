using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using wawa.Schemas;
using Random = UnityEngine.Random;

public class NonEuclidean : MonoBehaviour
{
    public KMBombInfo BombInfo;
    public KMBombModule BombModule;
    public KMAudio Audio;
    public KMModSettings modSettings;

    public Material[] colorMats;
    public GameObject cube;
    public GameObject theModule;
    public Sprite ColorSprite;
    public Sprite[] Sprites;
    public Sprite[] Fade;
    public SpriteRenderer Screen;
    public MeshRenderer Bord;
    public TextMesh labelText;
    public TextMesh scryText;

    public KMSelectable forward;
    public KMSelectable left;
    public KMSelectable right;
    public KMSelectable label;

    public class ModSettingsJSON {
        public bool ResetCorruption = true;
        public bool CurrentRoomScry = false;
    }

    List<List<int>> hexonimos35;
    int[][] universeMaze = new int[49][];
    List<List<int>> EveryHex = new List<List<int>>();
    List<List<int>> hexonimos = new List<List<int>>();
    Color[] colorMap = new Color[49];
    List<string> idMap = new List<string>();

    Dictionary<string, Sprite> sd = new Dictionary<string, Sprite>();

    static int moduleIdCounter = 1;
    int moduleId;
    private bool moduleSolved = false;

    string[] realIDmap = new string[49];
    List<int> deadOffsets = new List<int>();
    List<int> deadThree = new List<int>();

    void Awake() {
        moduleId = moduleIdCounter;
        var awijdwd = Enumerable.Range(-5, 11).ToList(); awijdwd.Remove(0);
        for (int i = 0; i < 3; i++) {
            var n = awijdwd.PickRandom(); awijdwd.Remove(n); deadOffsets.Add(n);
        } deadOffsets.Sort();

        // if you @ me to tell me these comments are giving AI, i will breathe down your neck with my putrid breath
        foreach (var spr in Sprites) { sd.Add(spr.name, spr); }
        foreach (var spr in Fade) { sd.Add(spr.name, spr); }

        // all 35 free hexonimos based on the following
        /*      
         * 6 42 43 44 45 46 47 48
         * 5 35 36 37 38 39 40 41
         * 4 28 29 30 31 32 33 34
         * 3 21 22 23 .. 25 26 27
         * 2 14 15 16 17 18 19 20
         * 1 7  8  9  10 11 12 13
         * 0 0  1  2  3  4  5  6 
         *   0  1  2  3  4  5  6
        */
        hexonimos35 = new List<List<int>> {
            new List<int> { 0,7,14,21,28,35},
            new List<int> { 0,7,14,21,28,29},
            new List<int> { 0,7,14,21,28,22},
            new List<int> { 0,7,14,21,28,15},
            new List<int> { 0,7,14,21,22,29},
            new List<int> { 0,7,14,15,21,22},
            new List<int> { 0,7,8,14,21,22},
            new List<int> { 0,1,7,14,21,22},
            new List<int> { 0,7,8,14,15,21},
            new List<int> { 0,7,14,21,22,23},
            new List<int> { 0,7,14,15,16,21},
            new List<int> { 1,8,15,21,22,23},
            new List<int> { 1,8,14,15,22,23},
            new List<int> { 1,7,8,15,22,23},
            new List<int> { 0,1,8,15,22,23},
            new List<int> { 1,7,8,15,16,22},
            new List<int> { 1,8,14,15,16,22},
            new List<int> { 0,7,14,15,16,22},
            new List<int> { 0,1,7,14,15,22},
            new List<int> { 0,7,14,15,22,29},
            new List<int> { 0,7,8,14,15,22},
            new List<int> { 0,1,7,8,14,15},
            new List<int> { 1,8,14,15,16,23},
            new List<int> { 1,8,9,14,15,16},
            new List<int> { 1,7,8,15,16,23},
            new List<int> { 0,7,14,15,16,23},
            new List<int> { 0,7,14,15,22,23},
            new List<int> { 0,7,9,14,15,16},
            new List<int> { 0,7,8,9,14,16},
            new List<int> { 1,7,8,9,14,16},
            new List<int> { 0,1,2,7,8,14},
            new List<int> { 0,1,7,8,9,15},
            new List<int> { 0,1,7,8,9,16},
            new List<int> { 0,7,8,15,16,23}
        };

        // set colors of each cell using colors.png
        ResetColorMap();
        
        // IDs of every cell but flipped vertically because god wouldn't rail me a new one when i asked
        idMap = new List<string> {
            "VK","VBK1","VBK2","BK","BTK2","BTK1","TK",
            "MVK1","V","VB","B","BT","T","GTK1",
            "MVK2","MV","VW","BW","TW","GT","GTK2",
            "MK","M","MW","W","GW","G","GK",
            "RMK2","RM","RW","OW","YW","YG","YGK2",
            "RMK1","R","RO","O","OY","Y","YGK1",
            "RK","ROK1","ROK2","OK","OYK2","OYK1","YK",
        };

        // find every unique rotation/reflection of each hexonimo
        foreach (var hex in hexonimos35) {
            var variations = new List<List<int>> { hex };
            var vary = Rotate(hex);
            while (!variations.Any(z => z.SequenceEqual(vary))) {
                variations.Add(vary);
                vary = Rotate(vary);
            } vary = Reflect(vary);
            while (!variations.Any(z => z.SequenceEqual(vary))) {
                variations.Add(vary);
                vary = Rotate(vary);
            } EveryHex.AddRange(variations);
        }

        // find every unique position of each hexonimo
        foreach (var hex in EveryHex) 
            for (int y = 0; y < 7; y++) 
                for (int x = 0; x < 7; x++) {
                    if (!hex.Any(z =>
                            CY(z + x) != CY(z) || //if x leaves bounds ( /wraps around sinces its 1d... ) 
                            z + (y * 7) > 48)) {  //if y leaves bounds
                        var newHex = new List<int>();
                        for (int i = 0; i < 6; i++) 
                            newHex.Add(hex[i] + x + (y * 7));
                        hexonimos.Add(newHex);
                    }
                }
        hexonimos.RemoveAll(z => z.Contains(24)); hexonimos.Shuffle(); //the middle cell, end of maze
       
        // root of Dancing Link Algo
        root = CreateRoot();
        for (int i = 0; i < 49; i++) {
            var header = CreateHeader(root, i);
            Headers.Add(header);
            matC.Add(new List<Node>());
        }

        // create nodes for Dancing Link Algo
        for (int i = 0; i < hexonimos.Count; i++) {
            Node buffer = new Node();
            var row = new List<Node>();
            for (int i2 = 0; i2 < 6; i2++) {
                var newNode = CreateDetail(
                    (i2 == 0) ? null : buffer,
                    Headers[hexonimos[i][i2]], i);
                buffer = newNode;
                row.Add(newNode);
                matC[newNode.H.ID].Add(newNode);
            } matR.Add(row);
        }

        // start Dancing Link Algo, randomly generates an exact cover of 8 hexonimos on the 7x7 board, excluding cell 24
        // algo is at the BOTTOM of the code
        Cover(Headers[24]);
        solution = Enumerable.Repeat(-1, 8).ToArray();
        DancingLinkAlgo(0);

        // debugging. instantiates cubes so i can see how the maze generated
        int id = 0;
        for (float z = -.06f / 10f; z < .07f / 10f; z += .02f / 10f)
            for (float x = -.06f / 10f; x < .07f / 10f; x += .02f / 10f) {
                var obj = Instantiate(cube, theModule.transform);

                var position = obj.transform.localPosition; position.x = x; position.y = obj.transform.localPosition.y + .01f; position.z = z - .05f;
                obj.transform.localPosition = position;

                obj.name = id.ToString(); id++; cubes.Add(obj);
            }
        Destroy(cube);
        ResetDebugCubes();

        // initialize universeMaze, -1 stands for doors, index is direction (l, u, r, d)
        for (int i = 0; i < 49; i++)
            universeMaze[i] = Enumerable.Repeat(-1, 4).ToArray();
        
        // places doors within every cell of each hexonimo
        for (int i = 0; i < 8; i++) {
            var hexNum = hexonimos[solution[i]];
            foreach (var num in hexNum) {
                if (hexNum.Contains(num - 1)) { universeMaze[num][0] = num - 1; } 
                if (hexNum.Contains(num + 7)) { universeMaze[num][1] = num + 7; } 
                if (hexNum.Contains(num + 1)) { universeMaze[num][2] = num + 1; } 
                if (hexNum.Contains(num - 7)) { universeMaze[num][3] = num - 7; } 
            }
        }

        // randomly connects every hexonimo so that the maze isn't untraversably evil, as in, evil, untraversably...
        for (int i = 0; i < 49; i++)
            PortalIdentificationNewModule[i] = new string[4] { ".", ".", ".", "." };
        hexes = solution.ToList().Shuffle();
        HexConnector();

        // generates portals
        for (int i = 0; i < 8; i++) {
            var hex = hexonimos[solution[i]];
            var adj = new HashSet<int>();
            foreach (var num in hex) {
                adj.Add(num - 1);
                adj.Add(num + 7);
                adj.Add(num + 1);
                adj.Add(num - 7);
            }

            var posCand = Enumerable.Range(0, 49).Where(x => 
                !adj.Contains(x) &&
                universeMaze[x].Contains(-1)).ToList();
            posCand.Remove(24);

            for (int i1 = 0; i1 < Ran(1,3); i1++) {
                try {
                    var first = hex
                        .Where(x => universeMaze[x].Contains(-1))
                        .PickRandom();
                    var second = posCand.PickRandom(); posCand.Remove(second);

                    CreatePortal(first, second,
                        Enumerable.Range(0, 4).Where(x => universeMaze[first][x] == -1).PickRandom(),
                        Enumerable.Range(0, 4).Where(x => universeMaze[second][x] == -1).PickRandom());
                }
                catch { break; }
            }
        }
        
        // debugging. lists every cell and each of their doors
        //for (int i = 0; i < 49; i++)
        //    Debug.Log(i + ":    " + universeMaze[i][0] + " " + universeMaze[i][1] + " " + universeMaze[i][2] + " " + universeMaze[i][3]);

        // LFA: "|" == initialize cell, "[]" == normal door, ## == portal to cell #, ".." == wall.
        //      walls are ordered: left, up, right, down.
        var MazeRenderer = new List<string>();
        string guh = "";
        for (int c = 0; c < 49; c++) {
            guh += "|";
            for (int d = 0; d < 4; d++) {
                if (universeMaze[c][d] != -1) {
                    var po = PortalIdentificationNewModule[c][d];
                    if (po == "p") {
                        if (universeMaze[c][d] < 10) guh += "0" + universeMaze[c][d];
                        else guh += universeMaze[c][d];
                    } else if (po == ".") guh += "[]";
                } else guh += "..";
            } if ((c + 1) % 7 == 0) { MazeRenderer.Add(guh); guh = ""; }
        } MazeRenderer.Reverse(); MazeRendererer = "";
        for (int i = 0; i < MazeRenderer.Count; i++)
            MazeRendererer += MazeRenderer[i] + "\n";

        Debug.LogFormat("[Non-Euclidean Maze #{0}] Generated Maze:\n{1}", moduleId, MazeRendererer);

        forward.OnInteract += delegate () {
            if (!disAnim) {
                if (main) ActuallyStart();
                else if (!moduleSolved) StartCoroutine(Forward());
            } return false; };
        left.OnInteract += delegate () { if (!moduleSolved && !disAnim && !main) Left(); return false; };
        right.OnInteract += delegate () { if (!moduleSolved && !disAnim && !main) Right(); return false; };
        label.OnInteract += delegate () { if (!moduleSolved && !disAnim && !main) if (view[7] != -1) StartGame(); return false; };

        label.OnHighlight += delegate () { if (!main) if (view[7] != -1 && !walking && !disAnim) labelText.text = "[" + labelText.text + "]"; };
        label.OnHighlightEnded += delegate () { if (!main) if (view[7] != -1 && !walking && !disAnim) labelText.text = realIDmap[view[7]]; };

        left.OnHighlight += delegate () { left.gameObject.GetComponentInChildren<TextMesh>().text = "<"; };
        right.OnHighlight += delegate () { right.gameObject.GetComponentInChildren<TextMesh>().text = ">"; };
        forward.OnHighlight += delegate () { forward.gameObject.GetComponentInChildren<TextMesh>().text = "<"; };

        left.OnHighlightEnded += delegate () { left.gameObject.GetComponentInChildren<TextMesh>().text = ""; };
        right.OnHighlightEnded += delegate () { right.gameObject.GetComponentInChildren<TextMesh>().text = ""; };
        forward.OnHighlightEnded += delegate () { forward.gameObject.GetComponentInChildren<TextMesh>().text = ""; };

        labelColors = new Color[] {
            Color.white, Color.white, Color.white, Color.white, Color.white, Color.white, Color.white,
            Color.white, Color.white, Color.white, Color.white, Color.white, Color.black, Color.white,
            Color.white, Color.white, Color.black, Color.black, Color.black, Color.black, Color.black,
            Color.white, Color.black, Color.black, Color.black, Color.black, Color.black, Color.black,
            Color.white, Color.black, Color.black, Color.black, Color.black, Color.black, Color.black,
            Color.white, Color.black, Color.black, Color.black, Color.black, Color.black, Color.black,
            Color.white, Color.white, Color.white, Color.white, Color.black, Color.black, Color.black,
        };

        LocateDeadZones(); ResetIdMap();
        moduleId = moduleIdCounter++;
    }

    Color[] labelColors;
    string MazeRendererer;
    string[][] PortalIdentificationNewModule = new string[49][];
    void CreatePortal(int first, int second, int fd, int sd)
    {
        universeMaze[first][fd] = second;
        universeMaze[second][sd] = first;

        PortalIdentificationNewModule[first][fd] = "p";
        PortalIdentificationNewModule[second][sd] = "p";
    }

    void ResetColorMap()
    {
        var colSpr = ColorSprite.texture.GetPixels();
        for (int i = 0; i < colSpr.Length; i++)
            colorMap[i] = colSpr[i];
    }
    void ResetIdMap() {
        for (int i = 0; i < idMap.Count(); i++) {
            string guh = "";
            foreach (var c in idMap[i])
                guh += CaesarShift(deadThree.Contains(i) ? 
                    deadOffsets[Enumerable.Range(0,3).Where(x => deadThree[x] == i).ToList()[0]] : 0, c).ToString();
            realIDmap[i] = guh;
        }
    }
    Char CaesarShift(int offs, char c) {
        return char.IsLetter(c) ?
            (char)(((c + offs + 'A') % 26) + 'A') :
            (char)(((c + offs + '*') % 10) + '0'); // why the fuck does an asterick work oh mother mary
    }

    List<int> hexes = new List<int>();
    void HexConnector()
    {
        var adj = new List<int>();
        var hex = hexonimos[hexes[0]]; hexes.RemoveAt(0);
        int next = Ran(1, hexes.Count());
        for (int i = 0; i < next; i++) {
            var first = hex
                .Where(x => universeMaze[x].Contains(-1))
                .PickRandom();

            if (CY(first + 1) == CY(first)) adj.Add(first + 1);
            if (CY(first - 1) == CY(first)) adj.Add(first - 1);
            if (first + 7 <= 48) adj.Add(first + 7);
            if (first - 7 >= 0) adj.Add(first - 7);

            var second = hexonimos[hexes[0]]
                .Where(x => universeMaze[x].Contains(-1) && !adj.Contains(x))
                .PickRandom();

            CreatePortal(first, second, 
                Enumerable.Range(0, 4).Where(x => universeMaze[first][x] == -1).PickRandom(), 
                Enumerable.Range(0, 4).Where(x => universeMaze[second][x] == -1).PickRandom());

            adj.Clear();
            if (i != next - 1) hexes.RemoveAt(0); 
        } if (hexes.Count > 1) HexConnector();
    }
    
    int stage = 0;
    bool transgender = false;
    void StartGame() {
        if (walking || transgender) return;
        transgender = true;

        stage++;
        if (stage == 4) { EndGame(); return; }
        else if (stage > 0) DeDeActivate(stage - 1);

        ResetDebugCubes();

        for (int i = 0; i < RealDeadZones.Count; i++)
            cubes[RealDeadZones[i]].GetComponent<MeshRenderer>().material = colorMats[9];

        int trunk = 0; hexes = solution.ToList().Shuffle();
        for (int i = 0; i < hexes.Count - 1; i++) {
            int ajwdi = hexonimos[hexes[trunk]].Count(x => !RealDeadZones.Contains(x));
            int ajwdi2 = hexonimos[hexes[i + 1]].Count(x => !RealDeadZones.Contains(x));
            if (ajwdi < ajwdi2) trunk = i + 1;
        }
        pos = hexonimos[hexes[trunk]].Where(x => !RealDeadZones.Contains(x)).PickRandom(); hexes.Clear();
        cubes[pos].GetComponent<MeshRenderer>().material = colorMats[8];

        flooded = new List<int>() { pos };
        LocateEnd(0, 0);

        universeMaze[end][endD] = 24;
        universeMaze[24][3] = end;

        Debug.LogFormat("[Non-Euclidean Maze #{0}] Stage {1}: Cell {2} was deactivated, exit found in Cell {3}",
                        moduleId, stage, idMap[deadThree[stage - 1]], idMap[end]);

        disAnim = true; type = 0;
        if (stage > 1) StartCoroutine(PanAfricanism(Color.green));
        FindView(); CreateView(0);
    }

    void DeDeActivate(int v) {
        RealDeadZones.Clear();
        for (int i = 0; i < 3; i++)
            if (i != v)
                RealDeadZones.AddRange(DeadZones[i]);
    }

    void EndGame() {
        disAnim = true; type = 0;
        StartCoroutine(DisentegrationAnim(Screen.sprite, sd["start"]));
        StartCoroutine(PanAfricanism(Color.green));

        Debug.LogFormat("[Non-Euclidean Maze #{0}] Every journey comes to an end.", moduleId);
        GetComponent<KMBombModule>().HandlePass(); moduleSolved = true;
    }

    IEnumerator PanAfricanism(Color col) {
        float t = 0f;
        while (t < 1) {
            Bord.material.SetColor("_Color", Color.Lerp(Color.black, col, t)); t += .05f;
            yield return new WaitForSeconds(0.05f);
        } Bord.material.SetColor("_Color", col);
        t = 0f;
        while (t < 1) {
            Bord.material.SetColor("_Color", Color.Lerp(col, Color.black, t)); t += .05f;
            yield return new WaitForSeconds(0.05f);
        } Bord.material.SetColor("_Color", Color.black);
    }

    List<int> view;
    int dir = 1;
    int pos = 0;

    bool walking = false;
    IEnumerator Forward() {
        if (view[7] == -1 || walking)
            yield break;
        walking = true;
        for (int i = 1; i < 5; i++) {
            CreateView(i);
            yield return new WaitForSeconds(0.05f);
        }
        cubes[pos].GetComponent<MeshRenderer>().material = colorMats[solution.IndexOf(x => hexonimos[x].Contains(pos))];
        pos = view[7]; dir = view[14];
        cubes[pos].GetComponent<MeshRenderer>().material = colorMats[8];
        FindView();

        walking = false;

        if (pos == 24) {
            universeMaze[end][endD] = -1;
            universeMaze[24][3] = -1;
            transgender = false;
            StartGame();
        }
        else if (RealDeadZones.Contains(pos) && stage > 0) { KillYouFerociously(); yield break; }


        //labelText.text = pos + " " + M(dir, 4);

    }

    bool badthey = false;
    void KillYouFerociously()
    {
        disAnim = true; badthey = true; type = 0; stage = 0;
        Debug.LogFormat("[Non-Euclidean Maze #{0}] Failing to succeed does not mean failing to progress. Loser.", moduleId);
        universeMaze[end][endD] = -1;
        universeMaze[24][3] = -1;

        if (reset) {
            DeadZones.Clear(); deadThree.Clear();

            deadOffsets.Clear();
            var awijdwd = Enumerable.Range(-5, 11).ToList(); awijdwd.Remove(0);
            for (int i = 0; i < 3; i++) {
                var n = awijdwd.PickRandom();
                awijdwd.Remove(n); deadOffsets.Add(n);
            }
            deadOffsets.Sort();
            LocateDeadZones(); ResetIdMap();
        }
        GetComponent<KMBombModule>().HandleStrike();
        transgender = false;
        ResetDebugCubes(); ResetColorMap();

        labelText.text = ""; scryText.text = "";
        
        StartCoroutine(DisentegrationAnim(Screen.sprite, sd["start"]));
        StartCoroutine(PanAfricanism(Color.red));
    }

    List<int> DeadZoneMap;
    List<List<int>> DeadZones = new List<List<int>>();
    List<int> RealDeadZones = new List<int>();
    void LocateDeadZones() {
        var range = Enumerable.Range(0, 49).Where(x => idMap[x].Contains("K"));
        var cant = new HashSet<int> { 24 };
        foreach (var num in range)
            cant.Add(num);
        
        for (int i = 0; i < 3; i++) { //how much zone
            var zone = Enumerable.Range(0, 49).Where(x => !cant.Contains(x)).PickRandom();

            var adj = new HashSet<int> { zone };
            for (int i2 = 0; i2 < 2; i2++) { //how big zone
                var c = adj.Count();
                for (int i3 = 0; i3 < c; i3++) {
                    var z = adj.ElementAt(i3);
                    if (CY(z + 1) == CY(z)) adj.Add(z + 1);
                    if (CY(z - 1) == CY(z)) adj.Add(z - 1);
                    if (z + 7 <= 48) adj.Add(z + 7);
                    if (z - 7 >= 0) adj.Add(z - 7);
                }
            }

            foreach (var num in adj)
                cant.Add(num);

            adj.Remove(24);
            DeadZones.Add(adj.ToList());
            deadThree.Add(zone);
        }

        Debug.LogFormat("[Non-Euclidean Maze #{0}] Current corrupting cells & offsets: {1}", moduleId, 
            idMap[deadThree[0]] + " " + deadOffsets[0] + ", " + 
            idMap[deadThree[1]] + " " + deadOffsets[1] + ", " + 
            idMap[deadThree[2]] + " " + deadOffsets[2]);
    }


    List<int> flooded = new List<int>();
    bool backwart = false;
    void LocateEnd(int step, int ind) {
        var adj = new HashSet<int>();
        foreach (var num in flooded.GetRange(ind, flooded.Count - ind)) {
            var lis = universeMaze[num].Where(x =>
                x != -1 &&
                !RealDeadZones.Contains(x) &&
                !flooded.Contains(x));
            foreach (var num2 in lis)
                adj.Add(num2);
        } ind = flooded.Count();
        flooded.AddRange(adj.ToList().Shuffle());

        if (adj.Count == 0) {
            flooded.Reverse();
            foreach (var num in flooded) {
                if (!backwart) {
                    if (universeMaze[num].Contains(-1)) {
                        end = num; endD = Enumerable.Range(0, 4).Where(x => universeMaze[num][x] == -1).PickRandom(); flooded.Clear();
                        flooded = new List<int>() { end };
                        backwart = true;
                        LocateEnd(0, 0);
                        break;
                    }
                }
                else { pos = num; backwart = false; flooded.Clear(); break; }
            }
        }
        else LocateEnd(step + 1, ind);
    }

    int end = 0;
    int endD = 0;

    int type = 0;
    void CreateView(int iter)
    {
        var realTex = new Texture2D(160, 160, TextureFormat.ARGB32, false);
        var realPixels = Enumerable.Repeat(Color.clear, 160 * 160).ToArray();

        List<string> iterS = new List<string>();
        List<int> iterI = new List<int>();
        switch (iter) { //hahahahahahahahahahhahahahahahhahahaha
            case 0: iterS = new List<string> { "0f0", "0l0", "0r0", "0f1", "0l1", "0r1", "0f2", "0f3", "0f4", "0f5", "0f6" };
                iterI = new List<int> { 6, 0, 1, 7, 2, 3, 8, 9, 10, 11, 12 }; break;
            case 1: iterS = new List<string> { "1f0", "1l0", "0r0", "1f1", "1l1", "1r1", "1f2", "1f3", "1f4", "1f5", "1f6" };
                iterI = new List<int> { 6, 0, 1, 7, 2, 3, 8, 9, 10, 11, 12 }; break;
            case 2: iterS = new List<string> { "2f0", "2f1", "2l1", "2r1", "2f2", "2l2", "2r2", "2f3", "2f4", "2f5", "2f6", "2f7" };
                iterI = new List<int> { 6, 7, 2, 3, 8, 4, 5, 9, 10, 11, 12, 13 }; break;
            case 3: iterS = new List<string> { "3f1", "3l1", "3r1", "3f2", "3l2", "3r2", "3f3", "3f4", "3f5", "3f6", "3f7" };
                iterI = new List<int> { 7, 2, 3, 8, 4, 5, 9, 10, 11, 12, 13 }; break;
            case 4: iterS = new List<string> { "0f0", "0l0", "0r0", "0f1", "0l1", "0r1", "0f2", "0f3", "0f4", "0f5", "0f6" };
                iterI = new List<int> { 7, 2, 3, 8, 4, 5, 9, 10, 11, 12, 13 }; break;
        }

        for (int i = 0; i < iterS.Count; i++)
            if (view[iterI[i]] != -1)
                realPixels = Merge(realPixels, sd[iterS[i]], view[iterI[i]]);

        realTex.SetPixels(realPixels);
        realTex.Apply(); realTex.filterMode = FilterMode.Point;

        var finalSprite = Sprite.Create(realTex, new Rect(0, 0, realTex.width, realTex.height), new Vector2(0.5f, 0.5f));
        finalSprite.name = pos + "-" + dir;

        left.gameObject.GetComponentInChildren<TextMesh>().color = Color.white;
        if (view[2] == -1) left.gameObject.GetComponentInChildren<TextMesh>().color = Color.black;
        right.gameObject.GetComponentInChildren<TextMesh>().color = Color.white;
        if (view[3] == -1) right.gameObject.GetComponentInChildren<TextMesh>().color = Color.black;

        if (disAnim) {
            StartCoroutine(DisentegrationAnim(Screen.sprite, finalSprite));
            labelText.text = ""; scryText.text = "";

            left.gameObject.GetComponentInChildren<TextMesh>().color = labelColors[view[6]];
            right.gameObject.GetComponentInChildren<TextMesh>().color = labelColors[view[6]];
            if (view[0] != -1) left.gameObject.GetComponentInChildren<TextMesh>().color = Color.white;
            if (view[1] != -1) right.gameObject.GetComponentInChildren<TextMesh>().color = Color.white;

            labelText.color = labelColors[view[6]]; scryText.color = labelColors[view[6]]; 
        }
        else {
            if (iter == 0 && view[7] != -1) labelText.text = realIDmap[view[7]]; 
            else if (iter == 4 && view[8] != -1) labelText.text = realIDmap[view[8]]; 
            else labelText.text = "";

            if (iter == 0) scryText.text = realIDmap[view[7]];
            else if (iter == 4) scryText.text = realIDmap[view[7]];
            else scryText.text = "";

            left.gameObject.GetComponentInChildren<TextMesh>().color = labelColors[view[7]];
            right.gameObject.GetComponentInChildren<TextMesh>().color = labelColors[view[7]];
            if (view[2] != -1) left.gameObject.GetComponentInChildren<TextMesh>().color = Color.white;
            if (view[3] != -1 ) right.gameObject.GetComponentInChildren<TextMesh>().color = Color.white;

            labelText.color = labelColors[view[7]]; scryText.color = labelColors[view[7]];
            Screen.sprite = finalSprite;
        }
    }
    Color[] Merge(Color[] texPixels, Sprite obj, int val) {
        Rect r = obj.textureRect;
        var newPixels = obj.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height );
        var newestPixels = new Color[texPixels.Length];

        for (int i = 0; i < texPixels.Length; i++)
            newestPixels[i] = newPixels[i].a == 0 ?
                texPixels[i] : newPixels[i] * colorMap[val];
        return newestPixels;
    }
    void FindView()
    {
        // left1 right1 
        // left2 right2 
        // left3 right3 
        // pos for1 for2 for3 for4 for5 for6 for7 for8 
        // newdir
        view = Enumerable.Repeat(-1, 15).ToList();
        view[6] = pos;

        var newpos = pos;
        var newdir = dir;
        for (int i = 0; i < 7; i++) {
            var cell = universeMaze[newpos];
            var forward = cell[M(newdir, 4)];

            if (i < 3) {
                var left = cell[M(newdir - 1, 4)]; 
                var right = cell[M(newdir + 1, 4)]; 

                if (left != -1)
                    view[i * 2] = left;

                if (right != -1)
                    view[(i * 2) + 1] = right;
            }

            if (forward != -1) {
                view[i + 7] = forward;
                newdir = Array.IndexOf(universeMaze[forward], newpos) + 2;
                if (i == 0)
                    view[14] = newdir;
                newpos = forward;
            } else break;
        } 
        //Debug.Log(pos);
        //Debug.Log(universeMaze[pos][0] + " " + universeMaze[pos][1] + " " + universeMaze[pos][2] + " " + universeMaze[pos][3]);
        //Debug.Log(view[0] + "," + view[1] + "      " + pos + ",,,," + + view[7] + "," + view[8] + "," + view[9] + "," + view[10] + "," + view[11] + "," + view[12]);
    }
    bool disAnim = false;
    int[] stuff;
    IEnumerator DisentegrationAnim(Sprite prev, Sprite next) {
        //center, left, right
        var realTex = new Texture2D(160, 160, TextureFormat.ARGB32, false);
        float time = 0f; int end = 0;

        Rect r1 = prev.textureRect;
        var prevPixels = prev.texture.GetPixels((int)r1.x, (int)r1.y, (int)r1.width, (int)r1.height);
        Rect r2 = next.textureRect;
        var nextPixels = next.texture.GetPixels((int)r2.x, (int)r2.y, (int)r2.width, (int)r2.height);
        switch (type) {
            case 0:
                time = .075f; end = 8;
                stuff = new int[] {
                    8, 7, 6, 5, 4, 4, 5, 6, 7, 8,
                    7, 6, 5, 4, 3, 3, 4, 5, 6, 7,
                    6, 5, 4, 3, 2, 2, 3, 4, 5, 6,
                    5, 4, 3, 2, 1, 1, 2, 3, 4, 5,
                    4, 3, 2, 1, 0, 0, 1, 2, 3, 4,
                    4, 3, 2, 1, 0, 0, 1, 2, 3, 4,
                    5, 4, 3, 2, 1, 1, 2, 3, 4, 5,
                    6, 5, 4, 3, 2, 2, 3, 4, 5, 6,
                    7, 6, 5, 4, 3, 3, 4, 5, 6, 7,
                    8, 7, 6, 5, 4, 4, 5, 6, 7, 8,
                };
                break;
            case 1:
                time = .001f; end = 9;
                stuff = new int[] {
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                    9,8,7,6,5,4,3,2,1,0,
                };
                break;
            case 2:
                time = .001f; end = 9;
                stuff = new int[] {
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                    0,1,2,3,4,5,6,7,8,9,
                };
                break;
        }

        Color[] newestPixels; Sprite square;
        if (badthey) Audio.PlaySoundAtTransform("fucked_up_and_evil_dissolve", theModule.gameObject.transform);
        else if (stage < 2 && type == 0) Audio.PlaySoundAtTransform("dissolve", theModule.gameObject.transform);
        else if (type == 0) Audio.PlaySoundAtTransform("solve_dissolve", theModule.gameObject.transform);
        if (type == 0) yield return new WaitForSeconds(.4f);
        while (stuff[44] != 16) {
            newestPixels = new Color[prevPixels.Length];

            int i1 = 0;
            for (int y = 0; y < 160; y += 16) 
                for (int x = 0; x < 160; x += 16) {
                    if (stuff[i1] < end) square = sd["fade_0"];
                    else if (stuff[i1] - end < 8 && type == 0) square = sd["fade_" + (stuff[i1] - end)];
                    else square = sd["fade_8"];

                    i1++;
                    Rect r3 = square.textureRect;
                    var dis = square.texture.GetPixels((int)r3.x, (int)r3.y, (int)r3.width, (int)r3.height);

                    for (int y1 = 0; y1 < 16; y1++) 
                        for (int x1 = 0; x1 < 16; x1++) {
                            var pix = dis[x1 + (y1 * 16)]; int i2 = x + (y * 160) + x1 + (y1 * 160);
                            if (pix == Color.white) newestPixels[i2] = prevPixels[i2];
                            else if (pix.a == 0) newestPixels[i2] = nextPixels[i2];
                            else newestPixels[i2] = !badthey ? Color.black : Color.red;
                        }
                }

            realTex.SetPixels(newestPixels);
            realTex.Apply(); realTex.filterMode = FilterMode.Point;
            Screen.sprite = Sprite.Create(realTex, new Rect(0, 0, realTex.width, realTex.height), new Vector2(0.5f, 0.5f));

            for (int i = 0; i < stuff.Length; i++) stuff[i]++;
            if (stuff[44] == 20) break;

            yield return new WaitForSeconds(time);
        }

        Screen.sprite = next; //yay!!!!!!!!!!!
        scryText.text = realIDmap[view[6]];
        if (badthey) { main = true; badthey = false; scryText.text = ""; }
        else if (view[7] != -1) labelText.text = realIDmap[view[7]];
        if (moduleSolved) StartCoroutine(ReallyEndGame());
        disAnim = false;
    }

    IEnumerator ReallyEndGame() {
        var t = 0f;
        var pixels = Screen.sprite.texture.GetPixels();
        var realPixels = new Color[pixels.Length];
        var realTex = new Texture2D(160, 160, TextureFormat.ARGB32, false);
        while (t < 1f) {
            for (int i = 0; i < pixels.Length; i++)
                realPixels[i] = pixels[i] * Color.Lerp(Color.white, Color.green, t);

            realTex.SetPixels(realPixels);
            realTex.Apply(); realTex.filterMode = FilterMode.Point;
            Screen.sprite = Sprite.Create(realTex, new Rect(0, 0, realTex.width, realTex.height), new Vector2(0.5f, 0.5f));

            t += .05f; yield return new WaitForSeconds(0.05f);
        }
    }

    bool reset = true; bool scry = false; bool main = true;
    void Start() {
        reset = JsonConvert.DeserializeObject<ModSettingsJSON>(modSettings.Settings).ResetCorruption;
        scry = JsonConvert.DeserializeObject<ModSettingsJSON>(modSettings.Settings).CurrentRoomScry;
        if (scry) scryText.GetComponent<MeshRenderer>().enabled = true;
        Screen.sprite = sd["start"]; main = true;
    }
    
    void ActuallyStart() {
        pos = Ran(0, 48); while (pos == 24) pos = Ran(0, 48);
        disAnim = true; main = false;
        FindView(); CreateView(0);
    }

    List<int> Rotate(List<int> hex)
    {
        var newHex = new List<List<int>>();
        var newerHex = new List<int>();
        for (int i = 0; i < 6; i++) {
            var cur = Coord(hex[i]);
            newHex.Add(new List<int> { -cur[1], cur[0] });
        }
        while (newHex.Any(z => z[0] < 0))
            foreach (var con in newHex)
                con[0]++;
        for (int i = 0; i < 6; i++)
            newerHex.Add(ID(newHex[i][0], newHex[i][1]));
        
        newerHex.Sort(); return newerHex;
    }
    List<int> Reflect(List<int> hex)
    {
        var newHex = new List<List<int>>();
        var newerHex = new List<int>();
        for (int i = 0; i < 6; i++) {
            var cur = Coord(hex[i]);
            newHex.Add(new List<int> { -cur[0], cur[1] });
        }
        while (newHex.Any(z => z[0] < 0))
            foreach (var con in newHex)
                con[0]++;
        for (int i = 0; i < 6; i++)
            newerHex.Add(ID(newHex[i][0], newHex[i][1]));
        
        newerHex.Sort(); return newerHex;
    }

    void Right() { if (!walking) { dir++; disAnim = true; type = 2; FindView(); CreateView(0); } }
    void Left() { if (!walking) { dir--; disAnim = true; type = 1; FindView(); CreateView(0); } }

    void ResetDebugCubes() {
        int ID = 0;
        foreach (var num in solution) {
            if (num != -1)
                foreach (var num2 in hexonimos[num])
                    cubes[num2].GetComponent<MeshRenderer>().material = colorMats[ID];
            ID++;
        }
    }

    List<GameObject> cubes = new List<GameObject>();
    Node root;
    List<List<Node>> matR = new List<List<Node>>();
    List<List<Node>> matC = new List<List<Node>>();

    List<Node> Headers = new List<Node>();
    int[] solution = new int[8];

    public class Node
    {
        public Node U;
        public Node D;
        public Node L;
        public Node R;
        public Node H;
        public bool Header;
        public int ID;
        public int Size;

        //public Node() { }

    }

    Node CreateRoot()
    {
        Node root = new Node();
        root.L = root;
        root.R = root;
        root.ID = -1;
        return root;
    }
    Node CreateHeader(Node root, int id)
    {
        Node head = new Node();
        head.R = root;
        head.L = root.L;
        head.R.L = head;
        head.L.R = head;
        head.U = head;
        head.D = head;
        head.H = head;
        head.Size = 0;
        head.ID = id;
        head.Header = true;
        return head;
    }
    Node CreateDetail(Node last, Node head, int id)
    {
        Node newNode = new Node();
        newNode.ID = id;
        if (last != null)
        {
            newNode.L = last;       //       -->        -->
            newNode.R = last.R;     //   last   newNode
            newNode.L.R = newNode;  //       <--        <--
            newNode.R.L = newNode;  //   
        }
        else
        {
            newNode.L = newNode;
            newNode.R = newNode;
        }
        newNode.H = head;
        head.Size++;
        newNode.D = head;
        newNode.U = head.U;
        newNode.U.D = newNode;
        newNode.D.U = newNode;
        newNode.Header = false;
        return newNode;
    }
    void Cover(Node data)
    {
        var col = data.H;

        col.R.L = col.L;
        col.L.R = col.R;
        for (Node row = col.D; !row.Header; row = row.D) {
            for (Node right = row.R; right.H != row.H; right = right.R) {
                right.U.D = right.D;
                right.D.U = right.U;
            }
        }
    }
    void Uncover(Node data)
    {
        var col = data.H;

        for (Node row = col.U; !row.Header; row = row.U) {
            for (Node left = row.L; left.H != row.H; left = left.L) {
                left.U.D = left;
                left.D.U = left;
            }
        }
        col.R.L = col;
        col.L.R = col;
    }

    bool DancingLinkAlgo(int s)
    {
        if (root.R.ID == -1) { return true; }

        var col = root.R; 
        for (Node head = col.R; head.ID != -1; head = head.R) { // iterate through headers to find cell with least amount of choices
            head.Size = 0;
            for (Node row = head.D; !row.Header; row = row.D) head.Size++; 
            if (head.Size < col.Size) col = head; 
        } 

        if (col.Size <= 0) return false; 

        int inc = 0;
        for (Node row = col.D; !row.Header; row = row.D) { // iterate through each choice found in *col*
            if (s == 8) { return true; }
            solution[s] = row.ID;

            // cover every column where a 1 appears in row
            // cover every row that has a 1 in any column just covered
            Cover(row);
            for (Node right = row.R; right.H != row.H; right = right.R) 
                Cover(right); 

            bool valid = DancingLinkAlgo(s + 1);
            if (valid) return true;

            Uncover(row);
            for (Node left = row.L; left.H != row.H; left = left.L)
                Uncover(left);       

            inc++;
        }
        Uncover(col);
        return false;
    }

    List<int> Coord(int id) { return new List<int> { M(id, 7), (int)Mathf.Floor(id / 7) }; }
    int ID(int x, int y) { return (y * 7) + x; }
    int CX(int id) { return M(id, 7); }
    int CY(int id) { return (id >= 0) ? (int)Mathf.Floor(id / 7) : (int)Mathf.Floor(id / 7) - 1; }

    int M(int x, int m) {
        int r = x % m;
        return r < 0 ? r + m : r;
    }
    int Ran(int a, int b) { return Random.Range(a, b + 1); }

    static readonly TweaksEditorSettings TweaksEditorSettings = TweaksEditorSettings
        .CreateListing("Non-Euclidean Maze", "frogNonEuclideanMaze")
        .Register<ModuleModSetting>()
        .BuildAndClear();

}

[Serializable]
struct ModuleModSetting
{
    [TweaksSetting.Checkbox("Reset corruption points upon failure? Default true.")]
    public bool ResetCorruption { get; set; }

    [TweaksSetting.Checkbox("Always see the label of your current cell position? Default false.")]
    public bool CurrentRoomScry { get; set; }

}