using System.Collections.Generic;
using UnityEngine;

namespace AuctionEmpire
{
    public sealed class AuctionRoom : MonoBehaviour
    {
        Transform product, cameraPivot;
        CharacterController controller;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly HashSet<KeyCode> held = new HashSet<KeyCode>();
        float yaw, pitch;
        bool dragging;
        public Camera View { get; private set; }
        public bool Inspecting { get; private set; }

        Material Mat(string name, Color color, float metal = 0f, float gloss = 0.3f)
        {
            if (materials.TryGetValue(name, out var m)) return m;
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Diffuse") ?? Shader.Find("Sprites/Default");
            m = new Material(shader) { name = name, color = color };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            materials.Add(name, m); return m;
        }

        GameObject Shape(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, bool collision = true)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name;
            go.transform.SetParent(parent == null ? transform : parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collision) { var c = go.GetComponent<Collider>(); if (c != null) { c.enabled = false; Destroy(c); } }
            return go;
        }
        GameObject Box(string n, Vector3 p, Vector3 s, Material m, Transform t = null, bool c = true) => Shape(n, PrimitiveType.Cube, p, s, m, t, c);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public void Build()
        {
            var wall = Mat("Warm plaster", new Color(.59f,.56f,.48f));
            var floor = Mat("Walnut", new Color(.24f,.15f,.10f));
            var black = Mat("Charcoal", new Color(.065f,.075f,.085f));
            var gold = Mat("Brass", new Color(.74f,.48f,.19f), .65f, .5f);
            var red = Mat("Burgundy", new Color(.31f,.075f,.075f));
            Box("Floor", V(0,-.1f,0), V(14,.2f,18), floor);
            Box("Back wall", V(0,2.5f,9), V(14,5,.2f), wall);
            Box("Front wall", V(0,2.5f,-9), V(14,5,.2f), wall);
            Box("Left wall", V(-7,2.5f,0), V(.2f,5,18), wall);
            Box("Right wall", V(7,2.5f,0), V(.2f,5,18), wall);
            Box("Ceiling", V(0,5,0), V(14,.15f,18), wall);
            Box("Stage", V(0,.15f,6.2f), V(12,.3f,4.5f), floor);
            Box("Stage backdrop", V(0,2.3f,8.8f), V(11,4.1f,.15f), red);
            Box("Auction podium", V(2.5f,1,6.7f), V(1.25f,1.4f,.8f), floor);
            Box("Podium trim", V(2.5f,1.7f,6.7f), V(1.45f,.13f,1), gold);
            Box("Display plinth", V(0,.8f,4.8f), V(2.0f,1.0f,1.5f), black);
            Box("Display top", V(0,1.34f,4.8f), V(2.15f,.12f,1.6f), gold);
            Box("Central carpet", V(0,.012f,-1.8f), V(2.6f,.025f,10), red, null, false);
            for (int row = 0; row < 3; row++)
                for (int side = -1; side <= 1; side += 2)
                    for (int col = 0; col < 2; col++)
                    {
                        float x = side * (2.4f + col * 1.25f), z = 1.4f - row * 2.1f;
                        Box("Seat", V(x,.47f,z), V(.95f,.16f,.85f), red);
                        Box("Seat back", V(x,.92f,z-.36f), V(.95f,.9f,.13f), red);
                        for(int dx=-1;dx<=1;dx+=2) for(int dz=-1;dz<=1;dz+=2)
                            Box("Chair leg", V(x+dx*.36f,.23f,z+dz*.3f), V(.10f,.46f,.10f), black);
                    }
            Person("Auctioneer", V(2.5f,.3f,7.25f), new Color(.11f,.13f,.19f));
            Person("Dealer", V(-4.5f,0,3.1f), new Color(.15f,.22f,.31f));
            Person("Collector", V(4.5f,0,3.1f), new Color(.26f,.17f,.12f));
            Person("Reseller", V(5.6f,0,-5), new Color(.19f,.29f,.22f));
            RenderSettings.ambientLight = new Color(.55f,.53f,.49f);
            var sun = new GameObject("Key Light"); sun.transform.SetParent(transform); sun.transform.rotation = Quaternion.Euler(48,-35,0);
            var light = sun.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.05f; light.shadows = LightShadows.Soft;
            for (int i = -1; i <= 1; i++)
            {
                var lamp = new GameObject("Stage lamp"); lamp.transform.SetParent(transform); lamp.transform.position = V(i*3,4.5f,3.5f);
                lamp.transform.rotation = Quaternion.Euler(65,0,0); var l = lamp.AddComponent<Light>(); l.type = LightType.Spot; l.range = 12; l.spotAngle = 72; l.intensity = 2.1f; l.color = new Color(1,.88f,.72f);
            }
            var player = new GameObject("Player"); player.transform.SetParent(transform); player.transform.position = V(0,.05f,-4.2f);
            controller = player.AddComponent<CharacterController>(); controller.height = 1.8f; controller.radius = .32f; controller.center = V(0,.9f,0); controller.stepOffset = .35f;
            cameraPivot = new GameObject("View pivot").transform; cameraPivot.SetParent(player.transform,false); cameraPivot.localPosition = V(0,1.65f,0);
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.gameObject.SetActive(false);
            var cameraObject = new GameObject("Auction Camera"); cameraObject.transform.SetParent(cameraPivot,false);
            View = cameraObject.AddComponent<Camera>(); View.fieldOfView = 66; View.nearClipPlane = .05f; View.farClipPlane = 100; View.clearFlags = CameraClearFlags.SolidColor; View.backgroundColor = new Color(.09f,.10f,.11f);
            cameraObject.AddComponent<AudioListener>();
        }

        void Person(string n, Vector3 p, Color clothes)
        {
            var body = Mat(n+" fabric", clothes); var skin = Mat("Skin", new Color(.64f,.43f,.30f)); var shoes = Mat("Shoes", new Color(.055f,.055f,.055f));
            Shape(n+" head", PrimitiveType.Sphere,p+V(0,1.64f,0),V(.30f,.35f,.29f),skin);
            Box(n+" torso",p+V(0,1.1f,0),V(.48f,.66f,.28f),body);
            for(int s=-1;s<=1;s+=2) { Box(n+" arm",p+V(s*.32f,1.1f,0),V(.15f,.57f,.17f),body); Box(n+" leg",p+V(s*.13f,.42f,0),V(.20f,.76f,.23f),shoes); }
        }

        public void ShowLot(Lot lot)
        {
            if (product != null) { product.gameObject.SetActive(false); Destroy(product.gameObject); }
            product = new GameObject(lot.Name).transform; product.SetParent(transform,false); product.localPosition = V(0,1.48f,4.8f);
            var brass = Mat("Product brass",new Color(.79f,.56f,.25f),.7f,.55f);
            var dark = Mat("Product black",new Color(.075f,.08f,.09f),.2f);
            var wood = Mat("Crate wood",new Color(.46f,.28f,.13f));
            var silver = Mat("Aluminium",new Color(.48f,.53f,.57f),.7f,.55f);
            var glass = Mat("Screen",new Color(.12f,.32f,.40f),.25f,.75f);
            var ivory = Mat("Ivory",new Color(.88f,.83f,.66f));
            switch(lot.Kind)
            {
                case ProductKind.Watch:
                    var watch = Shape("Watch case",PrimitiveType.Cylinder,V(0,.26f,0),V(.66f,.08f,.66f),brass,product,false); watch.transform.localRotation=Quaternion.Euler(90,0,0);
                    var face=Shape("Dial",PrimitiveType.Cylinder,V(0,.26f,-.09f),V(.55f,.013f,.55f),ivory,product,false); face.transform.localRotation=Quaternion.Euler(90,0,0);
                    Box("Hour hand",V(0,.32f,-.11f),V(.028f,.17f,.016f),dark,product,false); Box("Minute hand",V(.09f,.26f,-.11f),V(.20f,.021f,.016f),dark,product,false);
                    for(int i=0;i<12;i++){float a=i*Mathf.PI/6; Box("Dial marker",V(Mathf.Sin(a)*.23f,.26f+Mathf.Cos(a)*.23f,-.105f),V(.025f,.025f,.012f),dark,product,false);}
                    Box("Crown",V(0,.60f,0),V(.12f,.10f,.12f),brass,product,false); break;
                case ProductKind.Crate:
                    Box("Crate",V(0,.35f,0),V(1.1f,.7f,.85f),wood,product,false);
                    for(int s=-1;s<=1;s+=2) { Box("Band",V(s*.40f,.35f,0),V(.10f,.73f,.89f),dark,product,false); }
                    Box("Lid",V(0,.72f,0),V(1.14f,.08f,.90f),wood,product,false); break;
                case ProductKind.Laptop:
                    Box("Base",V(0,.05f,0),V(1.2f,.10f,.82f),silver,product,false);
                    Box("Keyboard",V(0,.11f,.03f),V(1.0f,.025f,.45f),dark,product,false);
                    Box("Monitor",V(0,.44f,.37f),V(1.2f,.76f,.09f),dark,product,false);
                    Box("Display",V(0,.44f,.315f),V(1.08f,.65f,.025f),glass,product,false); break;
                case ProductKind.Radio:
                    Box("Radio cabinet",V(0,.33f,0),V(1.2f,.66f,.45f),wood,product,false);
                    Box("Speaker grille",V(-.28f,.34f,-.24f),V(.48f,.45f,.035f),dark,product,false);
                    Box("Tuning panel",V(.27f,.45f,-.24f),V(.43f,.18f,.03f),ivory,product,false);
                    for(int s=-1;s<=1;s+=2){ var knob=Shape("Knob",PrimitiveType.Cylinder,V(.27f+s*.12f,.24f,-.27f),V(.12f,.04f,.12f),brass,product,false); knob.transform.localRotation=Quaternion.Euler(90,0,0); } break;
                case ProductKind.Chair:
                    Box("Chair seat",V(0,.40f,0),V(.70f,.10f,.64f),wood,product,false);
                    Box("Cushion",V(0,.48f,0),V(.65f,.09f,.58f),ivory,product,false);
                    Box("Chair back",V(0,.78f,.28f),V(.67f,.70f,.11f),wood,product,false);
                    for(int s=-1;s<=1;s+=2)for(int z=-1;z<=1;z+=2)Box("Leg",V(s*.28f,.20f,z*.25f),V(.07f,.40f,.07f),wood,product,false); break;
                case ProductKind.Camera:
                    Box("Camera body",V(0,.30f,0),V(.9f,.55f,.35f),dark,product,false);
                    Box("Metal trim",V(0,.53f,0),V(.91f,.13f,.36f),silver,product,false);
                    var lens=Shape("Lens",PrimitiveType.Cylinder,V(0,.31f,-.30f),V(.39f,.19f,.39f),dark,product,false); lens.transform.localRotation=Quaternion.Euler(90,0,0);
                    var optical=Shape("Optics",PrimitiveType.Cylinder,V(0,.31f,-.50f),V(.29f,.02f,.29f),glass,product,false); optical.transform.localRotation=Quaternion.Euler(90,0,0); break;
            }
        }

        public void SetInspection(bool on)
        {
            Inspecting = on;
            if (on) { View.transform.SetParent(transform,false); View.transform.position=V(0,2.05f,2.65f); View.transform.LookAt(V(0,1.85f,4.8f)); }
            else { View.transform.SetParent(cameraPivot,false); View.transform.localPosition=Vector3.zero; View.transform.localRotation=Quaternion.identity; if(product!=null) product.localRotation=Quaternion.identity; }
        }

        public void RotateLot(float degrees) { if (product != null) product.Rotate(0,degrees,0,Space.Self); }
        public void HandleInput(Event e, Rect worldRect)
        {
            if (e.type == EventType.KeyDown) held.Add(e.keyCode);
            if (e.type == EventType.KeyUp) held.Remove(e.keyCode);
            if (e.type == EventType.MouseDown && e.button==1 && worldRect.Contains(e.mousePosition)) { dragging=true; e.Use(); }
            if (e.type == EventType.MouseUp && e.button==1) dragging=false;
            if (e.type == EventType.MouseDrag && e.button==1 && dragging)
            {
                if(Inspecting) RotateLot(e.delta.x*.8f);
                else { yaw+=e.delta.x*.25f; pitch=Mathf.Clamp(pitch-e.delta.y*.25f,-75,75); }
                e.Use();
            }
        }
        void OnApplicationFocus(bool focus) { if(!focus){held.Clear(); dragging=false;} }
        void Update()
        {
            if(controller==null || Inspecting) return;
            controller.transform.rotation=Quaternion.Euler(0,yaw,0); cameraPivot.localRotation=Quaternion.Euler(pitch,0,0);
            float x=(held.Contains(KeyCode.D)?1:0)-(held.Contains(KeyCode.A)?1:0), z=(held.Contains(KeyCode.W)?1:0)-(held.Contains(KeyCode.S)?1:0);
            Vector3 motion=controller.transform.TransformDirection(V(x,0,z).normalized)*3.5f; motion.y=-3f;
            controller.Move(motion*Time.deltaTime);
        }
        void OnDestroy(){ foreach(var m in materials.Values) if(m!=null) Destroy(m); }
    }
}
