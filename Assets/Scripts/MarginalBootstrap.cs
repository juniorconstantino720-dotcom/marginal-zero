using System.Collections.Generic;
using UnityEngine;

// Marginal Zero - simulador de corrida de rua original, sem paywall.
// Mundo, carros e HUD sao procedurais (nenhum asset copiado/licenciado).
public class MarginalBootstrap : MonoBehaviour
{
    private class CarSpec
    {
        public string Name; public int Cost; public float TopSpeed; public float Accel;
        public float Grip; public Color Paint; public float Length; public float Width;
        public CarSpec(string n, int c, float top, float acc, float grip, Color p, float len, float wid)
        { Name = n; Cost = c; TopSpeed = top; Accel = acc; Grip = grip; Paint = p; Length = len; Width = wid; }
    }

    private readonly CarSpec[] cars =
    {
        new CarSpec("Vetor Hatch S",      0,     46f, 15f, 8.5f, new Color(0.85f,0.20f,0.16f), 4.1f, 1.80f),
        new CarSpec("Kubo Sedan Turbo",   6000,  52f, 17f, 8.0f, new Color(0.12f,0.35f,0.85f), 4.6f, 1.85f),
        new CarSpec("Rampa Coupe Drift",  14000, 55f, 19f, 6.8f, new Color(0.95f,0.55f,0.08f), 4.4f, 1.88f),
        new CarSpec("Faro Muscle V8",     26000, 60f, 21f, 7.2f, new Color(0.10f,0.10f,0.12f), 4.8f, 1.95f),
        new CarSpec("Zero GT Prototype",  45000, 68f, 24f, 9.5f, new Color(0.55f,0.15f,0.85f), 4.5f, 1.98f),
    };

    private Rigidbody rb;
    private Transform carRoot;
    private Renderer bodyRenderer;
    private Transform[] wheelPivots = new Transform[4];
    private Transform[] wheelMeshes = new Transform[4];
    private Camera cam;
    private Light sun;
    private readonly List<Transform> traffic = new List<Transform>();
    private readonly List<float> trafficDist = new List<float>();
    private readonly List<float> trafficSpeed = new List<float>();

    private float throttle, brake, steerInput, steerSmooth;
    private bool handbrake, nitroHeld;
    private bool touchGas, touchBrake, touchLeft, touchRight, touchHand, touchNitro;
    private int cameraMode; // 0 chase, 1 interna
    private bool garageOpen;
    private int selectedCar;
    private int credits;
    private int tuneEngine, tuneTires, tuneSuspension; // 0..5, so com creditos do jogo
    private float nitro = 0.5f;
    private float driftScore, driftChain, distanceEarned;
    private float dayTime = 0.35f;
    private int checkpointIndex;
    private readonly Vector3[] checkpoints =
    {
        new Vector3(0f, 0f, 180f), new Vector3(180f, 0f, 180f), new Vector3(180f, 0f, 0f),
        new Vector3(180f, 0f, -180f), new Vector3(0f, 0f, -180f), new Vector3(-180f, 0f, -180f),
        new Vector3(-180f, 0f, 0f), new Vector3(-180f, 0f, 180f),
    };
    private Transform checkpointMarker;
    private GUIStyle titleStyle, hudStyle, smallStyle, buttonStyle;
    private float fpsTimer, fpsAccum; private int fpsFrames; private float renderScale = 1f;
    private int nativeW, nativeH;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindFirstObjectByType<MarginalBootstrap>() != null) return;
        new GameObject("MarginalZero").AddComponent<MarginalBootstrap>();
    }

    private void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 2;
        QualitySettings.shadowDistance = 90f;
        nativeW = Screen.width; nativeH = Screen.height;
        credits = PlayerPrefs.GetInt("MZ_CREDITS", 5000);
        selectedCar = Mathf.Clamp(PlayerPrefs.GetInt("MZ_CAR", 0), 0, cars.Length - 1);
        tuneEngine = PlayerPrefs.GetInt("MZ_TUNE_ENGINE", 0);
        tuneTires = PlayerPrefs.GetInt("MZ_TUNE_TIRES", 0);
        tuneSuspension = PlayerPrefs.GetInt("MZ_TUNE_SUSP", 0);
        BuildWorld();
        BuildCar();
        BuildTraffic();
        ApplyCarSpec();
    }

    private static Material Mat(Color c, float metallic = 0f, float smooth = 0.25f, float emission = 0f)
    {
        Shader sh = Shader.Find("Standard");
        Material m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (emission > 0f && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        return m;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        if (parent != null) g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Destroy(g.GetComponent<Collider>());
        return g;
    }

    private void BuildWorld()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 120f;
        RenderSettings.fogEndDistance = 420f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

        GameObject sunGo = new GameObject("Sol");
        sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

        Material ground = Mat(new Color(0.23f, 0.30f, 0.22f));
        Material asphalt = Mat(new Color(0.13f, 0.13f, 0.15f), 0f, 0.35f);
        Material line = Mat(new Color(0.92f, 0.92f, 0.88f), 0f, 0.2f, 0.15f);
        Material sidewalk = Mat(new Color(0.45f, 0.45f, 0.47f));

        Box("Chao", null, new Vector3(0f, -0.55f, 0f), new Vector3(640f, 1f, 640f), ground, true);

        // Grade de ruas da cidade + marginal (anel externo largo).
        for (int i = -3; i <= 3; i++)
        {
            float p = i * 60f;
            Box("RuaX", null, new Vector3(p, 0.01f, 0f), new Vector3(14f, 0.04f, 500f), asphalt);
            Box("RuaZ", null, new Vector3(0f, 0.012f, p), new Vector3(500f, 0.04f, 14f), asphalt);
            for (int d = -8; d <= 8; d++)
            {
                if (d % 2 != 0) continue;
                Box("Faixa", null, new Vector3(p, 0.05f, d * 28f), new Vector3(0.35f, 0.02f, 7f), line);
                Box("Faixa", null, new Vector3(d * 28f, 0.052f, p), new Vector3(7f, 0.02f, 0.35f), line);
            }
        }
        // Marginal: anel de alta velocidade em volta da cidade.
        Box("MarginalN", null, new Vector3(0f, 0.02f, 240f), new Vector3(520f, 0.05f, 22f), asphalt);
        Box("MarginalS", null, new Vector3(0f, 0.02f, -240f), new Vector3(520f, 0.05f, 22f), asphalt);
        Box("MarginalL", null, new Vector3(240f, 0.02f, 0f), new Vector3(22f, 0.05f, 520f), asphalt);
        Box("MarginalO", null, new Vector3(-240f, 0.02f, 0f), new Vector3(22f, 0.05f, 520f), asphalt);
        Material barrier = Mat(new Color(0.75f, 0.75f, 0.78f), 0.4f, 0.5f);
        Box("Mureta", null, new Vector3(0f, 0.5f, 252f), new Vector3(520f, 1f, 0.6f), barrier, true);
        Box("Mureta", null, new Vector3(0f, 0.5f, -252f), new Vector3(520f, 1f, 0.6f), barrier, true);
        Box("Mureta", null, new Vector3(252f, 0.5f, 0f), new Vector3(0.6f, 1f, 520f), barrier, true);
        Box("Mureta", null, new Vector3(-252f, 0.5f, 0f), new Vector3(0.6f, 1f, 520f), barrier, true);

        // Predios nos quarteiroes, com janelas emissivas simples.
        System.Random rng = new System.Random(12345);
        Color[] palette =
        {
            new Color(0.55f,0.50f,0.46f), new Color(0.42f,0.47f,0.55f),
            new Color(0.62f,0.55f,0.48f), new Color(0.38f,0.40f,0.44f),
            new Color(0.58f,0.48f,0.42f),
        };
        Material windowMat = Mat(new Color(1f, 0.85f, 0.45f), 0f, 0.4f, 0.9f);
        for (int bx = -3; bx < 3; bx++)
        for (int bz = -3; bz < 3; bz++)
        {
            float cx = bx * 60f + 30f, cz = bz * 60f + 30f;
            Box("Calcada", null, new Vector3(cx, 0.03f, cz), new Vector3(44f, 0.06f, 44f), sidewalk);
            int count = 2 + rng.Next(3);
            for (int k = 0; k < count; k++)
            {
                float w = 10f + (float)rng.NextDouble() * 10f;
                float h = 12f + (float)rng.NextDouble() * 38f;
                float x = cx + (float)(rng.NextDouble() - 0.5) * 24f;
                float z = cz + (float)(rng.NextDouble() - 0.5) * 24f;
                Material bm = Mat(palette[rng.Next(palette.Length)], 0.1f, 0.35f);
                Box("Predio", null, new Vector3(x, h * 0.5f, z), new Vector3(w, h, w), bm, true);
                Box("Janelas", null, new Vector3(x, h * 0.55f, z + w * 0.51f),
                    new Vector3(w * 0.8f, h * 0.7f, 0.1f), windowMat);
            }
        }

        // Postes e arvores ao longo das ruas principais.
        Material pole = Mat(new Color(0.25f, 0.25f, 0.28f), 0.6f, 0.5f);
        Material lamp = Mat(new Color(1f, 0.9f, 0.6f), 0f, 0.4f, 1.6f);
        Material trunk = Mat(new Color(0.32f, 0.22f, 0.14f));
        Material leaves = Mat(new Color(0.16f, 0.38f, 0.18f));
        for (int i = -4; i <= 4; i++)
        {
            float p = i * 55f;
            Box("Poste", null, new Vector3(8.5f, 3f, p), new Vector3(0.25f, 6f, 0.25f), pole);
            Box("Luz", null, new Vector3(8.5f, 6.1f, p), new Vector3(0.7f, 0.25f, 0.7f), lamp);
            Box("Poste", null, new Vector3(p, 3f, -8.5f), new Vector3(0.25f, 6f, 0.25f), pole);
            Box("Luz", null, new Vector3(p, 6.1f, -8.5f), new Vector3(0.7f, 0.25f, 0.7f), lamp);
            if (i % 2 == 0)
            {
                Box("Tronco", null, new Vector3(-9.5f, 1f, p + 12f), new Vector3(0.4f, 2f, 0.4f), trunk);
                GameObject copa = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                copa.name = "Copa";
                copa.transform.position = new Vector3(-9.5f, 3.4f, p + 12f);
                copa.transform.localScale = new Vector3(3.2f, 2.6f, 3.2f);
                copa.GetComponent<Renderer>().sharedMaterial = leaves;
                Destroy(copa.GetComponent<Collider>());
            }
        }

        // Marcador do proximo checkpoint da corrida de rua.
        checkpointMarker = new GameObject("Checkpoint").transform;
        Material ring = Mat(new Color(0.1f, 0.9f, 1f), 0f, 0.4f, 1.8f);
        Box("ArcoL", checkpointMarker, new Vector3(-6f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), ring);
        Box("ArcoR", checkpointMarker, new Vector3(6f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), ring);
        Box("ArcoTopo", checkpointMarker, new Vector3(0f, 6.2f, 0f), new Vector3(12.5f, 0.5f, 0.5f), ring);
        MoveCheckpoint();

        GameObject camGo = new GameObject("Camera");
        cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 500f;
        cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
        camGo.AddComponent<AudioListener>();
    }

    private void MoveCheckpoint()
    {
        Vector3 p = checkpoints[checkpointIndex % checkpoints.Length];
        checkpointMarker.position = p;
        Vector3 next = checkpoints[(checkpointIndex + 1) % checkpoints.Length];
        checkpointMarker.rotation = Quaternion.LookRotation(next - p, Vector3.up);
    }

    private void BuildCar()
    {
        carRoot = new GameObject("CarroJogador").transform;
        carRoot.position = new Vector3(3f, 0.6f, -20f);
        rb = carRoot.gameObject.AddComponent<Rigidbody>();
        rb.mass = 1200f;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 2.5f;
        rb.centerOfMass = new Vector3(0f, -0.25f, 0f);
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        BoxCollider col = carRoot.gameObject.AddComponent<BoxCollider>();
        col.size = new Vector3(1.85f, 0.75f, 4.4f);
        col.center = new Vector3(0f, 0.15f, 0f);

        Material paint = Mat(cars[selectedCar].Paint, 0.55f, 0.85f);
        Material dark = Mat(new Color(0.06f, 0.06f, 0.08f), 0.3f, 0.6f);
        Material glass = Mat(new Color(0.10f, 0.16f, 0.22f), 0.8f, 0.95f);
        Material lightF = Mat(new Color(1f, 0.95f, 0.8f), 0f, 0.4f, 2f);
        Material lightR = Mat(new Color(0.9f, 0.08f, 0.08f), 0f, 0.4f, 1.6f);

        GameObject body = Box("Carroceria", carRoot, new Vector3(0f, 0.05f, 0f),
            new Vector3(1.82f, 0.55f, 4.35f), paint);
        bodyRenderer = body.GetComponent<Renderer>();
        Box("Capo", carRoot, new Vector3(0f, 0.30f, 1.45f), new Vector3(1.70f, 0.16f, 1.5f), paint);
        Box("Cabine", carRoot, new Vector3(0f, 0.55f, -0.25f), new Vector3(1.60f, 0.55f, 2.0f), glass);
        Box("Aerofolio", carRoot, new Vector3(0f, 0.62f, -2.05f), new Vector3(1.75f, 0.08f, 0.42f), dark);
        Box("SuporteAeroL", carRoot, new Vector3(-0.7f, 0.42f, -2.05f), new Vector3(0.08f, 0.35f, 0.3f), dark);
        Box("SuporteAeroR", carRoot, new Vector3(0.7f, 0.42f, -2.05f), new Vector3(0.08f, 0.35f, 0.3f), dark);
        Box("FarolL", carRoot, new Vector3(-0.62f, 0.18f, 2.19f), new Vector3(0.45f, 0.16f, 0.05f), lightF);
        Box("FarolR", carRoot, new Vector3(0.62f, 0.18f, 2.19f), new Vector3(0.45f, 0.16f, 0.05f), lightF);
        Box("Lanterna", carRoot, new Vector3(0f, 0.22f, -2.19f), new Vector3(1.5f, 0.14f, 0.05f), lightR);
        Box("Grade", carRoot, new Vector3(0f, -0.05f, 2.19f), new Vector3(1.1f, 0.28f, 0.05f), dark);

        Material tire = Mat(new Color(0.05f, 0.05f, 0.05f), 0f, 0.3f);
        Material rim = Mat(new Color(0.75f, 0.75f, 0.78f), 0.9f, 0.9f);
        Vector3[] wheelPos =
        {
            new Vector3(-0.88f, 0.02f, 1.45f), new Vector3(0.88f, 0.02f, 1.45f),
            new Vector3(-0.88f, 0.02f, -1.45f), new Vector3(0.88f, 0.02f, -1.45f),
        };
        for (int i = 0; i < 4; i++)
        {
            Transform pivot = new GameObject("RodaPivot" + i).transform;
            pivot.SetParent(carRoot, false);
            pivot.localPosition = wheelPos[i];
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Roda" + i;
            wheel.transform.SetParent(pivot, false);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(0.66f, 0.16f, 0.66f);
            wheel.GetComponent<Renderer>().sharedMaterial = tire;
            Destroy(wheel.GetComponent<Collider>());
            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Calota" + i;
            hub.transform.SetParent(pivot, false);
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hub.transform.localScale = new Vector3(0.38f, 0.18f, 0.38f);
            hub.GetComponent<Renderer>().sharedMaterial = rim;
            Destroy(hub.GetComponent<Collider>());
            wheelPivots[i] = pivot;
            wheelMeshes[i] = wheel.transform;
        }
    }

    private void BuildTraffic()
    {
        Color[] colors =
        {
            new Color(0.8f,0.8f,0.82f), new Color(0.2f,0.3f,0.7f),
            new Color(0.7f,0.15f,0.15f), new Color(0.15f,0.5f,0.3f),
            new Color(0.9f,0.7f,0.15f),
        };
        Material dark = Mat(new Color(0.08f, 0.08f, 0.10f), 0.3f, 0.6f);
        for (int i = 0; i < 10; i++)
        {
            Transform t = new GameObject("Trafego" + i).transform;
            Material paint = Mat(colors[i % colors.Length], 0.4f, 0.7f);
            GameObject trafBody = Box("Corpo", t, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.6f, 4.3f), paint, true);
            trafBody.GetComponent<Collider>().isTrigger = true;
            Box("Cabine", t, new Vector3(0f, 0.95f, -0.2f), new Vector3(1.6f, 0.55f, 2f), dark);
            traffic.Add(t);
            trafficDist.Add(i * 140f);
            trafficSpeed.Add(11f + (i % 4) * 2.5f);
        }
    }

    private void ApplyCarSpec()
    {
        CarSpec s = cars[selectedCar];
        if (bodyRenderer != null)
            bodyRenderer.sharedMaterial = Mat(s.Paint, 0.55f, 0.85f);
        carRoot.localScale = new Vector3(s.Width / 1.85f, 1f, s.Length / 4.4f);
        PlayerPrefs.SetInt("MZ_CAR", selectedCar);
        PlayerPrefs.Save();
    }

    private bool Owned(int i)
    {
        return i == 0 || PlayerPrefs.GetInt("MZ_OWNED_" + i, 0) == 1;
    }

    private void SaveProgress()
    {
        PlayerPrefs.SetInt("MZ_CREDITS", credits);
        PlayerPrefs.SetInt("MZ_TUNE_ENGINE", tuneEngine);
        PlayerPrefs.SetInt("MZ_TUNE_TIRES", tuneTires);
        PlayerPrefs.SetInt("MZ_TUNE_SUSP", tuneSuspension);
        PlayerPrefs.Save();
    }

    private void Update()
    {
        throttle = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || touchGas) ? 1f : 0f;
        brake = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || touchBrake) ? 1f : 0f;
        steerInput = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || touchLeft) steerInput -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || touchRight) steerInput += 1f;
        handbrake = Input.GetKey(KeyCode.Space) || touchHand;
        nitroHeld = Input.GetKey(KeyCode.LeftShift) || touchNitro;
        if (Input.GetKeyDown(KeyCode.C)) cameraMode = 1 - cameraMode;
        if (Input.GetKeyDown(KeyCode.R)) ResetCar();
        if (Input.GetKeyDown(KeyCode.G)) ToggleGarage();

        // Ciclo dia/noite lento.
        dayTime = (dayTime + Time.deltaTime / 600f) % 1f;
        float sunAngle = dayTime * 360f - 90f;
        sun.transform.rotation = Quaternion.Euler(sunAngle, -35f, 0f);
        float daylight = Mathf.Clamp01(Mathf.Sin(dayTime * Mathf.PI * 2f) * 1.4f + 0.25f);
        sun.intensity = 0.15f + daylight * 1.15f;
        cam.backgroundColor = Color.Lerp(new Color(0.04f, 0.06f, 0.14f),
            new Color(0.45f, 0.65f, 0.85f), daylight);
        RenderSettings.fogColor = cam.backgroundColor;

        UpdateTraffic();
        UpdateCamera();
        AdaptResolution();

        if (carRoot.position.y < -5f) ResetCar();
        Vector3 target = checkpoints[checkpointIndex % checkpoints.Length];
        if (Vector3.Distance(carRoot.position, target) < 14f)
        {
            checkpointIndex++;
            credits += 800;
            MoveCheckpoint();
            SaveProgress();
        }
    }

    private void FixedUpdate()
    {
        if (garageOpen) return;
        CarSpec s = cars[selectedCar];
        float topSpeed = s.TopSpeed * (1f + tuneEngine * 0.04f);
        float accel = s.Accel * (1f + tuneEngine * 0.07f);
        float grip = s.Grip * (1f + tuneTires * 0.06f);

        Vector3 vel = rb.linearVelocity;
        Vector3 fwd = carRoot.forward;
        Vector3 right = carRoot.right;
        float fSpeed = Vector3.Dot(vel, fwd);
        float rSpeed = Vector3.Dot(vel, right);

        steerSmooth = Mathf.MoveTowards(steerSmooth, steerInput, Time.fixedDeltaTime * 3.2f);
        float speedFactor = Mathf.Clamp01(Mathf.Abs(fSpeed) / 9f) *
                            (1f - Mathf.Clamp01(Mathf.Abs(fSpeed) / topSpeed) * 0.45f);
        float yawRate = steerSmooth * (0.85f + tuneSuspension * 0.05f) * speedFactor *
                        Mathf.Sign(fSpeed == 0f ? 1f : fSpeed);
        if (handbrake && Mathf.Abs(fSpeed) > 6f) yawRate *= 1.55f;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, yawRate * Mathf.Rad2Deg * Time.fixedDeltaTime, 0f));

        float engine = 0f;
        if (throttle > 0f && fSpeed < topSpeed)
            engine = accel * (1f - Mathf.Clamp01(fSpeed / topSpeed) * 0.75f);
        if (brake > 0f)
        {
            if (fSpeed > 1f) engine = -26f;                 // freio
            else if (fSpeed > -12f) engine = -accel * 0.55f; // re
        }
        if (nitroHeld && nitro > 0f && throttle > 0f)
        {
            engine += 13f;
            nitro = Mathf.Max(0f, nitro - Time.fixedDeltaTime * 0.30f);
        }
        rb.AddForce(fwd * engine, ForceMode.Acceleration);
        rb.AddForce(Vector3.down * (4f + Mathf.Abs(fSpeed) * 0.12f), ForceMode.Acceleration);

        // Atrito lateral: freio de mao solta a traseira = drift.
        float lateralGrip = handbrake ? grip * 0.16f : grip;
        Vector3 newVel = rb.linearVelocity;
        float newRight = Vector3.Dot(newVel, right);
        newVel -= right * newRight * Mathf.Clamp01(lateralGrip * Time.fixedDeltaTime);
        if (handbrake) newVel -= fwd * Vector3.Dot(newVel, fwd) * 0.35f * Time.fixedDeltaTime;
        rb.linearVelocity = newVel;

        // Drift rende nitro e creditos (tudo gratis, sem paywall).
        float drift = Mathf.Abs(rSpeed);
        if (drift > 4f && Mathf.Abs(fSpeed) > 10f)
        {
            driftChain += drift * Time.fixedDeltaTime;
            driftScore += drift * Time.fixedDeltaTime * 12f;
            nitro = Mathf.Min(1f, nitro + Time.fixedDeltaTime * 0.10f);
        }
        else if (driftChain > 0f)
        {
            credits += Mathf.RoundToInt(driftChain * 22f);
            driftChain = 0f;
            SaveProgress();
        }
        distanceEarned += Mathf.Abs(fSpeed) * Time.fixedDeltaTime;
        if (distanceEarned > 500f)
        {
            distanceEarned = 0f;
            credits += 120;
            SaveProgress();
        }

        // Rodas visuais.
        float spin = fSpeed / 0.33f * Time.fixedDeltaTime * Mathf.Rad2Deg;
        for (int i = 0; i < 4; i++)
        {
            wheelMeshes[i].Rotate(spin, 0f, 0f, Space.Self);
            if (i < 2)
                wheelPivots[i].localRotation = Quaternion.Euler(0f, steerSmooth * 28f, 0f);
        }
    }

    private void UpdateTraffic()
    {
        // Loop retangular pelas ruas principais (x/z = +/-120).
        const float half = 120f;
        float perimeter = half * 8f;
        for (int i = 0; i < traffic.Count; i++)
        {
            trafficDist[i] = (trafficDist[i] + trafficSpeed[i] * Time.deltaTime) % perimeter;
            float d = trafficDist[i];
            float side = half * 2f;
            Vector3 pos; Vector3 dir;
            if (d < side) { pos = new Vector3(-half + d, 0f, half); dir = Vector3.right; }
            else if (d < side * 2f) { pos = new Vector3(half, 0f, half - (d - side)); dir = Vector3.back; }
            else if (d < side * 3f) { pos = new Vector3(half - (d - side * 2f), 0f, -half); dir = Vector3.left; }
            else { pos = new Vector3(-half, 0f, -half + (d - side * 3f)); dir = Vector3.forward; }
            Vector3 lane = new Vector3(dir.z, 0f, -dir.x) * 3.2f;
            traffic[i].position = pos + lane;
            traffic[i].rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }

    private void UpdateCamera()
    {
        if (cameraMode == 1)
        {
            Vector3 pos = carRoot.TransformPoint(new Vector3(-0.42f, 0.78f, -0.15f));
            cam.transform.position = pos;
            cam.transform.rotation = carRoot.rotation;
            cam.fieldOfView = 68f;
        }
        else
        {
            float speed = rb.linearVelocity.magnitude;
            Vector3 desired = carRoot.TransformPoint(new Vector3(0f, 3.1f, -9.5f - speed * 0.05f));
            cam.transform.position = Vector3.Lerp(cam.transform.position, desired,
                1f - Mathf.Exp(-6f * Time.deltaTime));
            Vector3 look = carRoot.position + carRoot.forward * 7f + Vector3.up * 1.1f;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation,
                Quaternion.LookRotation(look - cam.transform.position, Vector3.up),
                1f - Mathf.Exp(-8f * Time.deltaTime));
            cam.fieldOfView = 62f + Mathf.Clamp(speed * 0.22f, 0f, 12f);
        }
    }

    private void AdaptResolution()
    {
        fpsTimer += Time.unscaledDeltaTime;
        fpsAccum += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsTimer < 1.2f) return;
        float fps = fpsFrames / Mathf.Max(fpsAccum, 0.001f);
        fpsTimer = 0f; fpsAccum = 0f; fpsFrames = 0;
        float next = renderScale;
        if (fps < 45f) next = Mathf.Max(0.72f, renderScale - 0.08f);
        else if (fps > 57f) next = Mathf.Min(1f, renderScale + 0.05f);
        if (Mathf.Abs(next - renderScale) > 0.01f && nativeW > 0)
        {
            renderScale = next;
            Screen.SetResolution(Mathf.RoundToInt(nativeW * renderScale),
                Mathf.RoundToInt(nativeH * renderScale), true);
        }
    }

    private void ResetCar()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        carRoot.position = new Vector3(3f, 0.8f, -20f);
        carRoot.rotation = Quaternion.identity;
    }

    private void ToggleGarage()
    {
        garageOpen = !garageOpen;
        Time.timeScale = garageOpen ? 0f : 1f;
        touchGas = touchBrake = touchLeft = touchRight = touchHand = touchNitro = false;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 34, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        hudStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        smallStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 17, normal = { textColor = Color.white } };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 19, fontStyle = FontStyle.Bold };
    }

    private void OnGUI()
    {
        EnsureStyles();
        float w = Screen.width, h = Screen.height;
        float fSpeed = Vector3.Dot(rb.linearVelocity, carRoot.forward);
        int kmh = Mathf.RoundToInt(Mathf.Abs(fSpeed) * 3.6f);
        string gear = fSpeed < -0.5f ? "R" : (Mathf.Abs(fSpeed) < 0.5f ? "N" :
            Mathf.Clamp(1 + Mathf.FloorToInt(Mathf.Abs(fSpeed) / 11f), 1, 6).ToString());
        float rpm = 0.18f + Mathf.Repeat(Mathf.Abs(fSpeed) / 11f, 1f) * 0.78f;

        GUI.Box(new Rect(14f, 12f, 330f, 92f), "");
        GUI.Label(new Rect(26f, 16f, 320f, 40f), "MARGINAL ZERO", titleStyle);
        GUI.Label(new Rect(26f, 58f, 320f, 26f),
            "Creditos: " + credits + "  |  Sem paywall", smallStyle);
        GUI.Label(new Rect(26f, 80f, 320f, 26f),
            "Checkpoint: siga o arco azul  (+800)", smallStyle);

        // Velocimetro + RPM + nitro.
        GUI.Box(new Rect(w - 250f, h - 150f, 236f, 136f), "");
        GUI.Label(new Rect(w - 232f, h - 146f, 220f, 44f), kmh + " km/h  " + gear, hudStyle);
        GUI.Box(new Rect(w - 232f, h - 96f, 200f * rpm, 14f), "");
        GUI.Label(new Rect(w - 232f, h - 78f, 220f, 24f), "RPM", smallStyle);
        GUI.Box(new Rect(w - 232f, h - 50f, 200f * nitro, 14f), "");
        GUI.Label(new Rect(w - 232f, h - 32f, 220f, 24f), "NITRO (drift enche)", smallStyle);
        if (driftChain > 0.4f)
            GUI.Label(new Rect(w * 0.5f - 110f, h * 0.22f, 220f, 36f),
                "DRIFT +" + Mathf.RoundToInt(driftChain * 22f), hudStyle);

        // Minimapa simples: cidade, checkpoint e jogador.
        float mapSize = 150f;
        Rect map = new Rect(w - mapSize - 16f, 14f, mapSize, mapSize);
        GUI.Box(map, "");
        Vector3 cp = checkpoints[checkpointIndex % checkpoints.Length];
        GUI.Label(new Rect(map.x + (cp.x / 520f + 0.5f) * mapSize - 7f,
            map.y + (0.5f - cp.z / 520f) * mapSize - 10f, 20f, 20f), "◆", smallStyle);
        GUI.Label(new Rect(map.x + (carRoot.position.x / 520f + 0.5f) * mapSize - 7f,
            map.y + (0.5f - carRoot.position.z / 520f) * mapSize - 10f, 20f, 20f), "▲", smallStyle);

        if (GUI.Button(new Rect(14f, 116f, 150f, 52f), "GARAGEM", buttonStyle)) ToggleGarage();
        if (GUI.Button(new Rect(174f, 116f, 150f, 52f), "CAMERA", buttonStyle))
            cameraMode = 1 - cameraMode;
        if (GUI.Button(new Rect(14f, 178f, 150f, 52f), "RESET", buttonStyle)) ResetCar();

        if (garageOpen) { DrawGarage(w, h); return; }

        // Controles touch.
        float bw = 118f, bh = 118f;
        touchLeft = GUI.RepeatButton(new Rect(18f, h - bh - 18f, bw, bh), "◀", buttonStyle);
        touchRight = GUI.RepeatButton(new Rect(18f + bw + 14f, h - bh - 18f, bw, bh), "▶", buttonStyle);
        touchHand = GUI.RepeatButton(new Rect(18f, h - bh * 2f - 32f, bw, 84f), "DRIFT", buttonStyle);
        touchBrake = GUI.RepeatButton(new Rect(w - 268f, h - bh - 18f, bw, bh), "FREIO", buttonStyle);
        touchGas = GUI.RepeatButton(new Rect(w - 268f + bw + 14f, h - bh - 18f, bw, bh), "ACELERA", buttonStyle);
        touchNitro = GUI.RepeatButton(new Rect(w - 268f + bw + 14f, h - bh * 2f - 32f, bw, 84f), "NITRO", buttonStyle);
    }

    private void DrawGarage(float w, float h)
    {
        Rect panel = new Rect(w * 0.5f - 330f, h * 0.5f - 270f, 660f, 540f);
        GUI.Box(panel, "");
        GUI.Label(new Rect(panel.x + 24f, panel.y + 14f, 600f, 42f), "GARAGEM - tudo gratis jogando", titleStyle);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 60f, 600f, 28f),
            "Creditos: " + credits + " (drift, checkpoints e distancia)", smallStyle);
        for (int i = 0; i < cars.Length; i++)
        {
            float y = panel.y + 100f + i * 56f;
            string label = cars[i].Name + "  " + Mathf.RoundToInt(cars[i].TopSpeed * 3.6f) + " km/h";
            GUI.Label(new Rect(panel.x + 24f, y + 8f, 360f, 32f), label, smallStyle);
            string action = i == selectedCar ? "USANDO" :
                (Owned(i) ? "USAR" : "LIBERAR " + cars[i].Cost);
            if (GUI.Button(new Rect(panel.x + 420f, y, 210f, 44f), action, buttonStyle))
            {
                if (Owned(i)) { selectedCar = i; ApplyCarSpec(); }
                else if (credits >= cars[i].Cost)
                {
                    credits -= cars[i].Cost;
                    PlayerPrefs.SetInt("MZ_OWNED_" + i, 1);
                    selectedCar = i;
                    ApplyCarSpec();
                    SaveProgress();
                }
            }
        }
        float ty = panel.y + 100f + cars.Length * 56f + 8f;
        GUI.Label(new Rect(panel.x + 24f, ty, 600f, 28f),
            "Tuning (creditos do jogo): Motor " + tuneEngine + "/5  Pneus " + tuneTires +
            "/5  Suspensao " + tuneSuspension + "/5", smallStyle);
        if (GUI.Button(new Rect(panel.x + 24f, ty + 36f, 190f, 46f), "MOTOR +", buttonStyle))
            BuyTune(ref tuneEngine);
        if (GUI.Button(new Rect(panel.x + 230f, ty + 36f, 190f, 46f), "PNEUS +", buttonStyle))
            BuyTune(ref tuneTires);
        if (GUI.Button(new Rect(panel.x + 436f, ty + 36f, 190f, 46f), "SUSPENSAO +", buttonStyle))
            BuyTune(ref tuneSuspension);
        if (GUI.Button(new Rect(panel.x + 230f, panel.yMax - 62f, 200f, 48f), "VOLTAR", buttonStyle))
            ToggleGarage();
    }

    private void BuyTune(ref int level)
    {
        int cost = 1500 * (level + 1);
        if (level >= 5 || credits < cost) return;
        credits -= cost;
        level++;
        SaveProgress();
    }
}
