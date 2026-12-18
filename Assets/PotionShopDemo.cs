using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PotionShopDemo : MonoBehaviour
{
    [System.Serializable]
    public sealed class Ingredient
    {
        public string name;
        public Texture2D icon;
        public Sprite sprite;
        public Vector3 position;
    }

    public Camera view;
    public Vector3 spawn;
    public Ingredient[] ingredients;
    public Texture2D[] story;
    public Texture2D parchment;
    public Texture2D marker;
    public Texture2D scroll;
    public AudioClip ambience, collect, brew, doorSound, paper;
    public Material particleMaterial;
    public Transform cauldron, door;
    public Vector3 brewPoint, doorPoint;

    private CharacterController player;
    private SpriteRenderer[] pickups;
    private bool[] collected;
    private AudioSource effects;
    private AudioSource footsteps;
    private ParticleSystem steam;
    private int page;
    private int count;
    private int target = -1;
    private bool brewed;
    private bool checklist = true;
    private bool paused;
    private float yaw, pitch, fall, stepTime, toastUntil;
    private string toast;
    private GUIStyle label, small, heading, centered, button;
    private readonly Color cream = new(1f, .93f, .78f);
    private readonly Color ink = new(.22f, .12f, .17f);
    private readonly Color gold = new(1f, .76f, .37f);
    private bool Playing => page == 3;
    private int BrewTarget => ingredients.Length;
    private int DoorTarget => ingredients.Length + 1;

    private void Start()
    {
        if (cauldron == null) cauldron = GameObject.Find("Cauldron")?.transform;
        if (door == null) door = GameObject.Find("door")?.transform;
        player = new GameObject("Apprentice").AddComponent<CharacterController>();
        player.height = 1.65f;
        player.radius = .24f;
        player.center = Vector3.up * .825f;
        player.stepOffset = .22f;
        view.transform.SetParent(player.transform);
        view.transform.localPosition = Vector3.up * 1.48f;
        view.nearClipPlane = .055f;
        view.fieldOfView = 67f;
        collected = new bool[ingredients.Length];
        pickups = new SpriteRenderer[ingredients.Length];
        for (int i = 0; i < ingredients.Length; i++)
        {
            Ingredient item = ingredients[i];
            var sprite = new GameObject(item.name).AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(transform);
            sprite.sprite = item.sprite != null ? item.sprite :
                Sprite.Create(item.icon, new Rect(0, 0, item.icon.width, item.icon.height), new Vector2(.5f, .5f));
            sprite.transform.localScale = Vector3.one * (.47f / Mathf.Max(sprite.sprite.bounds.size.x, sprite.sprite.bounds.size.y));
            pickups[i] = sprite;
        }
        effects = gameObject.AddComponent<AudioSource>();
        var music = gameObject.AddComponent<AudioSource>();
        music.clip = ambience;
        music.loop = true;
        music.volume = .32f;
        if (ambience != null) music.Play();
        footsteps = gameObject.AddComponent<AudioSource>();
        footsteps.clip = MakeFootstep();
        footsteps.volume = .23f;
        steam = MakeParticles("Cauldron sparks", brewPoint, new Color(.94f, .57f, 1f), 3f, .25f);
        MakeParticles("Floating shop motes", spawn + new Vector3(0, 1.35f, 0), new Color(1f, .78f, .44f), 10f, 3f);
        AddWarmLight(new Vector3(-5.2f, 1.65f, -.65f), 2.6f);
        AddWarmLight(new Vector3(-3.1f, 1.62f, -.6f), 2.1f);
        ResetOrder();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-shop-smoke"))
            StartCoroutine(SmokeTest());
    }

    private void ResetOrder()
    {
        count = 0;
        target = -1;
        brewed = false;
        checklist = true;
        paused = false;
        toastUntil = 0f;
        player.enabled = false;
        player.transform.position = spawn;
        player.enabled = true;
        yaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(brewPoint - spawn, Vector3.up)).eulerAngles.y;
        pitch = 2f;
        fall = 0f;
        player.transform.rotation = Quaternion.Euler(0, yaw, 0);
        view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        for (int i = 0; i < pickups.Length; i++)
        {
            collected[i] = false;
            pickups[i].gameObject.SetActive(true);
        }
    }

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keys == null) return;
        if (!Playing)
        {
            if (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame)
                Advance();
            return;
        }
        if (keys.escapeKey.wasPressedThisFrame)
        {
            SetPaused(!paused);
            return;
        }
        if (paused) return;
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            SetPaused(true);
            return;
        }
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * .12f;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -78f, 78f);
        }
        player.transform.rotation = Quaternion.Euler(0, yaw, 0);
        view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);

        float x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) -
                  (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
        float z = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f) -
                  (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f);
        Vector3 move = Vector3.ClampMagnitude(player.transform.right * x + player.transform.forward * z, 1f);
        Vector3 before = player.transform.position;
        fall = player.isGrounded && fall < 0 ? -2f : Mathf.Max(-12f, fall - 22f * Time.deltaTime);
        player.Move((move * 2.65f + Vector3.up * fall) * Time.deltaTime);
        if (player.transform.position.y < spawn.y - 3f)
        {
            player.enabled = false;
            player.transform.position = spawn;
            player.enabled = true;
            fall = 0f;
        }
        if (player.isGrounded && Vector3.ProjectOnPlane(player.transform.position - before, Vector3.up).sqrMagnitude > .00001f &&
            Time.time >= stepTime)
        {
            stepTime = Time.time + .43f;
            footsteps.pitch = Random.Range(.91f, 1.08f);
            footsteps.Play();
        }
        if (keys.yKey.wasPressedThisFrame)
        {
            checklist = !checklist;
            Sound(paper);
        }

        target = FindTarget();
        for (int i = 0; i < pickups.Length; i++)
        {
            if (collected[i]) continue;
            var sprite = pickups[i];
            sprite.transform.position = IngredientPosition(i);
            sprite.transform.rotation = view.transform.rotation;
            sprite.color = i == target ? new Color(1f, .86f, .57f) : Color.white;
        }
        if (keys.eKey.wasPressedThisFrame) Interact(target);
    }

    private Vector3 IngredientPosition(int i) =>
        ingredients[i].position + Vector3.up * (.065f * Mathf.Sin(Time.time * 2.2f + i));

    private int FindTarget()
    {
        int best = -1;
        float bestScore = .975f;
        for (int i = 0; i <= DoorTarget; i++)
        {
            if (i < BrewTarget && collected[i]) continue;
            if (i == BrewTarget && (count != ingredients.Length || brewed)) continue;
            Vector3 p = i < BrewTarget ? IngredientPosition(i) : i == BrewTarget ? brewPoint : doorPoint;
            Vector3 offset = p - view.transform.position;
            float distance = offset.magnitude;
            if (distance > 2.65f || distance <= .05f) continue;
            float score = Vector3.Dot(view.transform.forward, offset / distance);
            if (score < bestScore) continue;
            if (Physics.Raycast(view.transform.position, offset / distance, out var hit, distance - .10f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Transform station = i == BrewTarget ? cauldron : i == DoorTarget ? door : null;
                if (station == null || (hit.transform != station && !hit.transform.IsChildOf(station))) continue;
            }
            best = i;
            bestScore = score;
        }
        return best;
    }

    private void Interact(int selected)
    {
        if (selected < 0) return;
        if (selected < BrewTarget)
        {
            if (collected[selected]) return;
            collected[selected] = true;
            pickups[selected].gameObject.SetActive(false);
            count++;
            Sound(collect);
            Notify(count == ingredients.Length ? "Everything is ready. Find the cauldron!" : "Collected " + ingredients[selected].name);
        }
        else if (selected == BrewTarget && count == ingredients.Length && !brewed)
        {
            brewed = true;
            steam.Emit(52);
            Sound(brew);
            Notify("Potion complete. Bring it to the door!");
        }
        else if (selected == DoorTarget)
        {
            if (!brewed)
            {
                Notify("Brew the potion before opening the shop door.");
                return;
            }
            Sound(doorSound);
            page = 4;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        target = -1;
    }

    private void Sound(AudioClip clip)
    {
        if (clip != null) effects.PlayOneShot(clip, .8f);
    }

    private void Notify(string message)
    {
        toast = message;
        toastUntil = Time.unscaledTime + 3.25f;
    }

    private void Advance()
    {
        if (page == 5)
        {
            ResetOrder();
            page = 0;
            return;
        }
        page++;
        if (Playing) SetPaused(false);
    }

    private void SetPaused(bool value)
    {
        paused = value;
        Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = value;
    }

    private void OnGUI()
    {
        InitStyles();
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        if (!Playing)
        {
            DrawStory(width, height);
            return;
        }
        if (count == ingredients.Length && !brewed) DrawMarker(brewPoint + Vector3.up * .32f, width, height);
        if (brewed) DrawMarker(doorPoint + Vector3.up * .47f, width, height);
        Fill(new Rect(width / 2f - 4f, height / 2f - 4f, 8f, 8f), new Color(.16f, .08f, .15f, .8f));
        Fill(new Rect(width / 2f - 2f, height / 2f - 2f, 4f, 4f), target >= 0 ? gold : cream);
        if (target >= 0)
        {
            string prompt = target < BrewTarget ? "E   Pick up " + ingredients[target].name :
                target == BrewTarget ? "E   Add ingredients" : brewed ? "E   Deliver potion" : "E   Check door";
            Strip(new Rect(width / 2 - 225, height / 2 + 27, 450, 40), prompt);
        }
        if (checklist) DrawChecklist(width);
        else
        {
            if (scroll != null) GUI.DrawTexture(new Rect(width - 177, 20, 33, 33), scroll, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(width - 138, 23, 130, 30), "Y   Show recipe", small);
        }
        Strip(new Rect(20, 22, 430, 41), brewed ? "Deliver the potion at the door" :
            count == ingredients.Length ? "Add ingredients to the cauldron" : "Find the ingredients for your first order");
        if (Time.unscaledTime < toastUntil)
            Strip(new Rect(width / 2 - 260, height - 92, 520, 44), toast);
        GUI.Label(new Rect(24, height - 37, 610, 26), "WASD  Move     Mouse  Look     E  Interact     Y  Recipe     Esc  Pause", small);
        if (paused)
        {
            Fill(new Rect(0, 0, width, height), new Color(.12f, .07f, .14f, .72f));
            GUI.Label(new Rect(width / 2 - 155, height / 2 - 116, 310, 60), "Shop paused", centered);
            if (GUI.Button(new Rect(width / 2 - 125, height / 2 - 36, 250, 49), "Resume", button)) SetPaused(false);
            if (GUI.Button(new Rect(width / 2 - 125, height / 2 + 28, 250, 49), "Return to title", button))
            {
                ResetOrder();
                page = 0;
            }
        }
    }

    private void DrawStory(float width, float height)
    {
        Fill(new Rect(0, 0, width, height), ink);
        int art = page > 3 ? page - 1 : page;
        if (story != null && art < story.Length && story[art] != null)
            GUI.DrawTexture(new Rect(0, 0, width, height), story[art], ScaleMode.ScaleToFit);
        float artWidth = Mathf.Min(width, height * 4f / 3f);
        float artHeight = artWidth * .75f;
        float buttonX = page is 1 or 2 or 4 ? .72f : .5f;
        float buttonY = page is 1 or 2 or 4 ? .555f : .608f;
        Rect action = new((width - artWidth) / 2f + artWidth * buttonX - 96,
            (height - artHeight) / 2f + artHeight * buttonY - 23, 192, 46);
        if (GUI.Button(action, GUIContent.none, GUIStyle.none)) Advance();
    }

    private void DrawChecklist(float width)
    {
        float x = width - 328;
        const float y = 27f;
        float height = 86 + 42 * ingredients.Length;
        Fill(new Rect(x, y, 305, height), new Color(.94f, .81f, .63f));
        if (parchment != null)
        {
            GUI.color = new Color(1f, 1f, 1f, .17f);
            GUI.DrawTexture(new Rect(x, y, 305, height), parchment, ScaleMode.StretchToFill);
            GUI.color = Color.white;
        }
        GUI.Label(new Rect(x + 19, y + 13, 280, 34), $"Recipe   {count}/{ingredients.Length}", heading);
        for (int i = 0; i < ingredients.Length; i++)
        {
            float row = y + 51 + i * 42;
            GUI.Label(new Rect(x + 19, row, 26, 33), collected[i] ? "✓" : "□", label);
            GUI.color = collected[i] ? Color.white : new Color(.16f, .095f, .13f);
            GUI.DrawTexture(new Rect(x + 48, row, 35, 33), ingredients[i].icon, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 94, row, 208, 33), ingredients[i].name, label);
        }
        GUI.Label(new Rect(x + 19, y + height - 29, 265, 24), "Y   Fold recipe", label);
    }

    private void DrawMarker(Vector3 world, float width, float height)
    {
        Vector3 dot = view.WorldToViewportPoint(world);
        if (dot.z < 0 || dot.x < .015f || dot.x > .985f || dot.y < .015f || dot.y > .985f) return;
        Rect rect = new(dot.x * width - 20, (1 - dot.y) * height - 20, 40, 40);
        if (marker != null) GUI.DrawTexture(rect, marker, ScaleMode.ScaleToFit);
        else GUI.Label(rect, "✦", centered);
    }

    private void Strip(Rect rect, string message)
    {
        Fill(rect, new Color(.18f, .10f, .19f, .91f));
        GUI.Label(rect, message, centered);
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void InitStyles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
        label.normal.textColor = ink;
        small = new GUIStyle(label) { fontSize = 16, fontStyle = FontStyle.Bold };
        small.normal.textColor = cream;
        heading = new GUIStyle(label) { fontSize = 25, fontStyle = FontStyle.Bold };
        centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        centered.normal.textColor = cream;
        button = new GUIStyle(GUI.skin.button) { fontSize = 19, fontStyle = FontStyle.Bold };
        button.normal.textColor = gold;
    }

    private AudioClip MakeFootstep()
    {
        var clip = AudioClip.Create("Soft floor step", 4200, 1, 22050, false);
        var sample = new float[4200];
        var random = new System.Random(17);
        float low = 0f;
        for (int i = 0; i < sample.Length; i++)
        {
            float t = i / 22050f;
            low = low * .86f + ((float)random.NextDouble() * 2 - 1) * .14f;
            sample[i] = (low * .63f + Mathf.Sin(t * 390f) * .16f) * Mathf.Exp(-t * 32f) * Mathf.Min(1, t * 560);
        }
        clip.SetData(sample, 0);
        return clip;
    }

    private ParticleSystem MakeParticles(string objectName, Vector3 point, Color color, float rate, float radius)
    {
        var obj = new GameObject(objectName);
        obj.SetActive(false);
        obj.transform.SetParent(transform);
        obj.transform.position = point;
        var particles = obj.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.03f, .14f);
        main.startSize = new ParticleSystem.MinMaxCurve(.015f, .045f);
        main.startColor = color;
        main.gravityModifier = -.025f;
        main.maxParticles = 120;
        var emission = particles.emission;
        emission.rateOverTime = rate;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial;
        if (particleMaterial == null) renderer.enabled = false;
        obj.SetActive(true);
        return particles;
    }

    private void AddWarmLight(Vector3 position, float intensity)
    {
        Light light = new GameObject("Warm shop light").AddComponent<Light>();
        light.transform.SetParent(transform);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = new Color(1f, .77f, .59f);
        light.range = 4f;
        light.intensity = intensity;
    }

    private IEnumerator SmokeTest()
    {
        yield return null;
        RunOrderTest();
        if (!Application.isEditor) Application.Quit();
    }

    public void RunOrderTest()
    {
        page = 0;
        ResetOrder();
        Advance();
        Advance();
        Advance();
        Interact(DoorTarget);
        if (!Playing) throw new System.Exception("Door accepted an incomplete order.");
        Interact(BrewTarget);
        if (brewed) throw new System.Exception("Cauldron accepted an incomplete order.");
        for (int i = 0; i < ingredients.Length; i++)
        {
            if (!AimAt(i)) throw new System.Exception("Could not target " + ingredients[i].name);
            Interact(FindTarget());
        }
        Interact(0);
        if (count != ingredients.Length) throw new System.Exception("Ingredient count mismatch.");
        if (!AimAt(BrewTarget)) throw new System.Exception("Cauldron could not be targeted.");
        Interact(FindTarget());
        if (!brewed) throw new System.Exception("Complete recipe could not brew.");
        if (!AimAt(DoorTarget)) throw new System.Exception("Door could not be targeted.");
        Interact(FindTarget());
        if (page != 4) throw new System.Exception("Delivery did not enter outro.");
        Advance();
        Advance();
        if (page != 0 || count != 0 || brewed) throw new System.Exception("Replay did not reset.");
        Debug.Log("POTION SHOP SMOKE TEST PASSED");
    }

    private bool AimAt(int index)
    {
        Vector3 point = index == BrewTarget ? brewPoint : index == DoorTarget ? doorPoint : IngredientPosition(index);
        for (float radius = .8f; radius <= 2.3f; radius += .35f)
        {
            for (int angle = 0; angle < 360; angle += 15)
            {
                Vector3 foot = point + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                foot.y = spawn.y;
                if (foot.x < -7.03f || foot.x > -1.9f || foot.z < -3.96f || foot.z > 1.39f) continue;
                player.enabled = false;
                if (!Physics.CheckCapsule(foot + Vector3.up * .27f, foot + Vector3.up * 1.39f, .22f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    player.transform.position = foot;
                    view.transform.rotation = Quaternion.LookRotation(point - view.transform.position);
                    if (FindTarget() == index)
                    {
                        player.enabled = true;
                        Debug.Log("POTION SHOP REACHABLE: " + index + " at " + foot);
                        return true;
                    }
                }
                player.enabled = true;
            }
        }
        return false;
    }
}
