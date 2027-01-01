using UnityEngine;

namespace ZombieSurvivor
{
    internal sealed class BattleAudio
    {
        // The listening session must never write preferences or resume a save.
        internal static readonly bool Comparing = Application.platform == RuntimePlatform.WindowsPlayer
            && EncounterSession.AutomatedRun
            && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zs-audio-check") >= 0;

        internal string ComparisonLabel { get; private set; }

        internal void ReadComparison(UnityEngine.InputSystem.Keyboard keyboard)
        {
            if (keyboard == null) return;
            if (keyboard.f6Key.wasPressedThisFrame) steps.mute = !steps.mute;
            else if (keyboard.f7Key.wasPressedThisFrame) music.mute = tension.mute = !music.mute;
            else if (keyboard.f8Key.wasPressedThisFrame) seashore.mute = !seashore.mute;
            else if (keyboard.f9Key.wasPressedThisFrame) steps.mute = music.mute = tension.mute = seashore.mute = false;
            else if (ComparisonLabel != null) return;

            string StateOf(AudioSource source) => source.mute ? "꺼짐" : "켜짐";
            ComparisonLabel = $"F6 발소리 {StateOf(steps)}    F7 음악 {StateOf(music)}    F8 파도 {StateOf(seashore)}    F9 모두 켜기";
            Debug.Log(ComparisonLabel);
        }

        internal enum StepSound { Walk, Run, Land }
        private const string VolumePreference = "Audio.MasterVolumePercent";
        private const string MutePreference = "Audio.Muted";
        private const float HeartRange = 14f;
        private const float VoiceRange = 20f;
        private const float SurveyInterval = .16f;
        private readonly EncounterSession session;
        private readonly AudioSource rain, wind, thunder;

        private static AudioClip WeatherNoise(int kind)
        {
            var noise = new System.Random(730 + kind);
            float low = 0, rumble = 0;
            return CreateClip(kind == 0 ? "Rain" : kind == 1 ? "Wind" : "Thunder", kind == 2 ? 3f : 8f, (t, u) =>
            {
                float white = (float)noise.NextDouble() * 2f - 1f;
                low += (white - low) * .078f;
                rumble += (low - rumble) * .028f;
                float seam = Mathf.Clamp01(Mathf.Min(u, 1 - u) * 500f);
                if (kind == 2) return seam * (rumble * 5 + white * .18f * Mathf.Exp(-22*t))
                    * (1 + .32f * Mathf.Sin(12*t)) * Mathf.Exp(-1.35f*t);
                float gust = .70f + .19f * Mathf.Sin(4 * Mathf.PI * u) + .10f * Mathf.Cos(10 * Mathf.PI * u);
                return seam * gust * (kind == 0 ? .28f * white + .65f * low : 3f * rumble);
            });
        }

        internal void Thunder(float exposure)
        {
            thunder.volume = .13f + .24f * exposure;
            thunder.Play();
        }

        private readonly GameObject root;
        private readonly AudioSource music;
        private readonly AudioSource engine;
        private readonly AudioClip combustion, motor;
        private readonly AudioSource earthquake;
        private readonly AudioSource seashore;
        private float shoreTarget;
        internal float QuakeDuration => earthquake.clip != null ? earthquake.clip.length : 0f;
        private readonly AudioSource tension;
        private readonly AudioSource heart;
        private readonly AudioSource playerHit, lift;
        private readonly AudioClip abdomenHit = Load("PlayerHurt");
        private readonly AudioClip upperHit = Load("PlayerHurtUpper");
        private readonly AudioClip lowerHit = Load("PlayerHurtLower");
        private readonly AudioSource steps;
        private readonly AudioClip clubImpact = Load("ClubImpact");
        private readonly AudioClip bulletImpact = Load("BulletImpact");
        private readonly AudioClip zombieIdle = Load("ZombieIdle");
        private readonly AudioClip zombieAttack = Load("ZombieAttack");
        private readonly AudioClip glassBreak;
        private readonly AudioClip switchClick;
        private readonly AudioClip doorThud;
        private readonly AudioClip generatorHum;
        private readonly AudioClip propScrape;
        private readonly AudioClip phoneRing;
        private readonly AudioClip[][] stepClips =
        {
            new[] { Load("WalkStep"), Load("WalkStep2"), Load("WalkStep3"), Load("WalkStep4") },
            new[] { Load("RunStep"), Load("RunStep2"), Load("RunStep3") },
            new[] { Load("LandingStep") }
        };
        private readonly int[] nextStepClip = new int[3];
        private readonly Voice[] zombieVoices;
        private readonly Voice[] impactVoices;
        private readonly System.Random variation = new System.Random();
        private float nextSurvey;
        private float nextIdle;
        private float nextBulletImpact;
        private const float HurtGain = .5f;
        private float combatGain = 1f;
        private float recoverAt = float.PositiveInfinity;
        private float heartTarget;
        private float tensionTarget;
        private float musicLevel, tensionLevel;
        private bool heartbeatActive;
        private bool preferencesChanged;
        internal int MasterVolume { get; private set; }
        internal bool Muted { get; private set; }

        private sealed class Voice
        {
            internal AudioSource Source;
            internal Vector3 Origin;
        }

        internal BattleAudio(EncounterSession owner)
        {
            session = owner;
            if (owner.ArenaCamera != null && owner.ArenaCamera.TryGetComponent<AudioListener>(out var listener)
                && !listener.TryGetComponent<CombatPeakGuard>(out _))
                listener.gameObject.AddComponent<CombatPeakGuard>();
            MasterVolume = Mathf.Clamp(PlayerPrefs.GetInt(VolumePreference, 100), 0, 100);
            Muted = PlayerPrefs.GetInt(MutePreference, 0) != 0;
            ApplyMasterVolume();
            root = new GameObject("Battle audio");
            root.transform.SetParent(owner.transform, false);
            combustion = CreateDriveTone(false);
            motor = CreateDriveTone(true);
            rain = CreateSource("Rain", WeatherNoise(0), true);
            wind = CreateSource("Wind", WeatherNoise(1), true);
            thunder = CreateSource("Thunder", WeatherNoise(2));
            engine = CreateSource("Vehicle powertrain", loop: true);
            music = CreateSource("Ambient score", Load("Ambient"), loop: true);
            earthquake = CreateSource("Opening earthquake", Load("Earthquake"));
            earthquake.volume = .68f;
            seashore = CreateSource("Seashore", Load("Seashore"), loop: true);
            tension = CreateSource("Tension score", Load("Tension"), loop: true);
            heart = CreateSource("Heartbeat", Load("Heartbeat"), loop: true);
            playerHit = CreateSource("Player hurt", abdomenHit);
            lift = CreateSource("Lifting effort", Load("LiftEffort"));
            steps = CreateSource("Player steps");
            zombieVoices = CreateVoices("Zombie voice", 4);
            impactVoices = CreateVoices("Enemy impact", 4);
            glassBreak = CreateGlassClip();
            switchClick = CreateClickClip();
            doorThud = CreateThudClip();
            generatorHum = CreateGeneratorClip();
            propScrape = CreateScrapeClip();
            phoneRing = CreatePhoneRingClip();
        }

        internal void SetMasterVolume(int percent)
        {
            percent = Mathf.Clamp(percent, 0, 100);
            if (MasterVolume == percent) return;
            MasterVolume = percent;
            if (!EncounterSession.AutomatedRun) PlayerPrefs.SetInt(VolumePreference, percent);
            preferencesChanged = true;
            ApplyMasterVolume();
        }

        internal void SetMuted(bool muted)
        {
            if (Muted == muted) return;
            Muted = muted;
            if (!EncounterSession.AutomatedRun) PlayerPrefs.SetInt(MutePreference, muted ? 1 : 0);
            preferencesChanged = true;
            ApplyMasterVolume();
        }

        private void ApplyMasterVolume() => AudioListener.volume = Muted ? 0f : MasterVolume / 100f;

        internal void SavePreferences()
        {
            if (!preferencesChanged) return;
            PlayerPrefs.Save();
            preferencesChanged = false;
        }

        private static AudioClip Load(string name) => Resources.Load<AudioClip>("BattleAudio/" + name);

        private AudioSource CreateSource(string name, AudioClip clip = null, bool loop = false)
        {
            var channel = new GameObject(name);
            channel.transform.SetParent(root.transform, false);
            var source = channel.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = loop;
            return source;
        }

        private Voice[] CreateVoices(string name, int count)
        {
            var voices = new Voice[count];
            for (int i = 0; i < count; i++)
            {
                var source = CreateSource(name);
                source.spatialBlend = 1f;
                source.dopplerLevel = 0f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1.5f;
                source.maxDistance = VoiceRange;
                voices[i] = new Voice { Source = source };
            }
            return voices;
        }

        internal void Reset(bool play)
        {
            StopEncounter();
            playerHit.Stop();
            playerHit.clip = abdomenHit;
            tensionTarget = 0f;
            nextSurvey = nextIdle = nextBulletImpact = 0f;
            tension.volume = tensionLevel = 0f;
            if (!play)
            {
                if (earthquake.clip != null) earthquake.Play();
                return;
            }
            rain.volume = wind.volume = 0;
            rain.Play();
            wind.Play();
            music.volume = musicLevel = .26f;
            double start = AudioSettings.dspTime + .06;
            if (music.clip != null) music.PlayScheduled(start);
            if (tension.clip != null) tension.PlayScheduled(start);
            if (OnCoast && seashore.clip != null)
            {
                seashore.volume = shoreTarget = ShoreLevel;
                seashore.PlayScheduled(start);
            }
        }

        private bool OnCoast => session.CurrentTheme == ArenaDistrict.Theme.SeasidePromenade;
        private float ShoreLevel => session.CurrentBuilding == null ? .12f : .028f;

        internal void StopEncounter()
        {
            StopEngine();
            earthquake.Stop();
            rain.Stop();
            wind.Stop();
            thunder.Stop();
            seashore.Stop();
            seashore.volume = shoreTarget = 0f;
            music.Stop();
            tension.Stop();
            StopHeartbeat();
            steps.Stop();
            StopLift();
            recoverAt = float.PositiveInfinity;
            SetCombatGain(1f);
            foreach (var voice in zombieVoices) voice.Source.Stop();
            foreach (var voice in impactVoices) voice.Source.Stop();
        }

        internal void SetPaused(bool paused, bool keepMusic)
        {
            Pause(engine, paused);
            Pause(earthquake, paused);
            Pause(rain, paused);
            Pause(wind, paused);
            Pause(thunder, paused);
            Pause(seashore, paused);
            if (!keepMusic)
            {
                Pause(music, paused);
                Pause(tension, paused);
            }
            Pause(heart, paused);
            Pause(playerHit, paused);
            Pause(lift, paused);
            Pause(steps, paused);
            foreach (var voice in zombieVoices) Pause(voice.Source, paused);
            foreach (var voice in impactVoices) Pause(voice.Source, paused);
        }

        private static void Pause(AudioSource source, bool paused)
        {
            if (paused) source.Pause();
            else source.UnPause();
        }

        internal void Tick()
        {
            if (Time.time >= nextSurvey)
            {
                nextSurvey = Time.time + SurveyInterval;
                SurveyEnemies();
                if (OnCoast) shoreTarget = ShoreLevel;
            }
            if (Time.time >= recoverAt)
            {
                float progress = (Time.time - recoverAt) / .17f;
                SetCombatGain(Mathf.SmoothStep(HurtGain, 1f, progress));
                if (progress >= 1f) recoverAt = float.PositiveInfinity;
            }
            float dt = Time.deltaTime;
            rain.volume = Mathf.MoveTowards(rain.volume, session.Rain * (.018f + .075f * session.Exposure), dt * .16f);
            wind.volume = Mathf.MoveTowards(wind.volume, session.Exposure * (.025f + .12f * session.Storm + .04f * session.Mist), dt * .15f);
            if (OnCoast) seashore.volume = Mathf.MoveTowards(seashore.volume, shoreTarget, dt * .095f);
            if (heartbeatActive)
            {
                heart.volume = Mathf.MoveTowards(heart.volume, .48f * heartTarget, dt * .6f);
                heart.pitch = Mathf.MoveTowards(heart.pitch, Mathf.Lerp(1f, 2.25f, heartTarget), dt * 1.35f);
            }
            musicLevel = Mathf.MoveTowards(musicLevel, Mathf.Lerp(.26f, .18f, tensionTarget), dt * .07f);
            tensionLevel = Mathf.MoveTowards(tensionLevel, .31f * tensionTarget, dt * .13f);
            ApplyScoreGain();
        }

        private void ApplyScoreGain()
        {
            // Keep the underlying crossfade independent of the brief gain reduction.
            float gain = Mathf.Lerp(1f, combatGain, .6f);
            music.volume = musicLevel * gain;
            tension.volume = tensionLevel * gain;
        }

        internal static float HeartPressure(float distance) => Mathf.InverseLerp(HeartRange, 2f, distance);

        internal Vector2 HeartbeatShake => heartbeatActive && session.IsRunning && !Muted && MasterVolume > 0
            && heart.isPlaying && heart.volume > 0f
            ? HeartbeatMotionAt(heart.timeSamples / (float)heart.clip.frequency) * Mathf.Lerp(.5f, 1f, heart.volume / .48f)
            : Vector2.zero;

        // Match the two transients in Heartbeat.wav. The sample position follows the current playback pitch.
        internal static Vector2 HeartbeatMotionAt(float seconds)
        {
            float first = BeatEnvelope(seconds - .04f);
            float second = BeatEnvelope(seconds - .235f) * .65f;
            return new Vector2(3f * (first - second), -(first + second));
        }

        private static float BeatEnvelope(float age) => Mathf.InverseLerp(0f, .025f, age)
            * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.025f, .14f, age)));

        private void StopHeartbeat()
        {
            heart.Stop();
            heart.volume = 0f;
            heart.pitch = 1f;
            heartTarget = 0f;
            heartbeatActive = false;
        }

        private void SurveyEnemies()
        {
            var enemies = session.ActiveEnemies;
            Vector3 player = session.Player.transform.position;
            float nearest = HeartRange * HeartRange;
            float nearestChase = VoiceRange * VoiceRange;
            float nearestDetector = float.PositiveInfinity;
            EnemyController idle = null;
            bool canVocalize = Time.time >= nextIdle;
            int start = canVocalize ? variation.Next(enemies.Count) : 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[(start + i) % enemies.Count];
                float distance = (enemy.transform.position - player).sqrMagnitude;
                nearest = Mathf.Min(nearest, distance);
                if (enemy.IsChasing) nearestChase = Mathf.Min(nearestChase, distance);
                if (enemy.HasPlayerInSight) nearestDetector = Mathf.Min(nearestDetector, distance);
                if (canVocalize && idle == null && distance < VoiceRange * VoiceRange) idle = enemy;
            }
            tensionTarget = Mathf.Max(.65f * HeartPressure(Mathf.Sqrt(nearest)), Mathf.InverseLerp(VoiceRange, 4f, Mathf.Sqrt(nearestChase)));
            if (float.IsPositiveInfinity(nearestDetector))
            {
                if (heartbeatActive) StopHeartbeat();
            }
            else if (heart.clip != null)
            {
                heartTarget = Mathf.Lerp(.36f, 1f, HeartPressure(Mathf.Sqrt(nearestDetector)));
                if (!heartbeatActive)
                {
                    heartbeatActive = true;
                    heart.volume = .34f * heartTarget;
                    heart.Play();
                }
            }
            if (idle == null) return;
            PlayZombie(idle, zombieIdle, .47f, attack: false);
            nextIdle = Time.time + Mathf.Lerp(1.7f, 3.6f, (float)variation.NextDouble());
        }

        private void SetCombatGain(float gain)
        {
            combatGain = gain;
            steps.volume = gain;
            ApplyScoreGain();
            if (session.Weapons != null) session.Weapons.SetShotGain(gain);
        }

        internal void StopLift() => lift.Stop();

        internal void PlayLift(bool push)
        {
            if (!session.IsRunning || lift.clip == null) return;
            lift.pitch = push ? 1.02f : .86f;
            lift.volume = push ? .48f : .32f;
            lift.Play();
        }

        internal void PlayPlayerHit(Health.HitRegion region)
        {
            playerHit.clip = region switch
            {
                Health.HitRegion.UpperBody => upperHit,
                Health.HitRegion.LowerBody => lowerHit,
                _ => abdomenHit
            };
            if (playerHit.clip == null) return;
            // Make room for the hurt cue without masking enemy warnings or changing AI hearing.
            SetCombatGain(HurtGain);
            recoverAt = Time.time + ArenaModels.HitDuration;
            playerHit.pitch = RandomPitch(.95f, 1.05f);
            playerHit.volume = .82f;
            playerHit.Play();
        }

        internal void PlayStep(StepSound step)
        {
            if (!session.IsRunning) return;
            int category = (int)step;
            var clips = stepClips[category];
            int index = nextStepClip[category];
            nextStepClip[category] = (index + 1) % clips.Length;
            AudioClip clip = clips[index];
            if (clip == null) return;
            steps.pitch = RandomPitch(.98f, 1.02f);
            float gain = step == StepSound.Walk ? .09f : step == StepSound.Run ? .34f : .48f;
            steps.PlayOneShot(clip, gain);
        }

        internal void PlayImpact(Vector3 position, bool melee)
        {
            // Several pellets can hit in the same frame. Keep the first audible impact.
            if (!melee && Time.time < nextBulletImpact) return;
            if (!melee) nextBulletImpact = Time.time + .035f;
            PlaySpatial(impactVoices, position, melee ? clubImpact : bulletImpact, combatGain * (melee ? .86f : .72f),
                RandomPitch(.94f, 1.07f), firstChannel: 0);
        }

        internal void PlayZombieAttack(EnemyController enemy) => PlayZombie(enemy, zombieAttack, .77f, attack: true);

        internal void PlayGlassBreak(Vector3 position) =>
            PlaySpatial(impactVoices, position, glassBreak, .82f, RandomPitch(.94f, 1.08f), firstChannel: 0);

        internal void PlaySwitchClick(Vector3 position) =>
            PlaySpatial(impactVoices, position, switchClick, .55f, RandomPitch(.96f, 1.04f), firstChannel: 0);

        internal void PlayDoorThud(Vector3 position) =>
            PlaySpatial(impactVoices, position, doorThud, .78f, RandomPitch(.90f, 1.06f), firstChannel: 0);

        internal void PlayBreachCue(Vector3 position) =>
            PlaySpatial(impactVoices, position, doorThud, .48f, .74f, firstChannel: 0);

        internal void PlayGeneratorStart(Vector3 position) =>
            PlaySpatial(impactVoices, position, generatorHum, .74f, 1f, firstChannel: 0);

        internal void PlayPropScrape(Vector3 position, float weight) =>
            PlaySpatial(impactVoices, position, propScrape, Mathf.Clamp(.42f + weight * .14f, .4f, .88f),
                Mathf.Lerp(1.18f, .72f, Mathf.InverseLerp(1f, 3.2f, weight)), firstChannel: 0);

        internal void PlayPhoneRing(Vector3 position) =>
            PlaySpatial(impactVoices, position, phoneRing, .65f, 1f, firstChannel: 0);

        private static AudioClip CreateClip(string name, float seconds, System.Func<float, float, float> sample)
        {
            const int rate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[count];
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)rate, i / (float)count), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Whole cycles in a two-second loop keep both the phase and slope continuous.
        private static AudioClip CreateDriveTone(bool electric) =>
            CreateClip(electric ? "Traction motor" : "Four cylinder", 2f, (t, u) =>
            {
                float phase = 2f * Mathf.PI * u;
                if (electric)
                {
                    float whine = 334 * phase + .22f * Mathf.Sin(7 * phase);
                    return .25f * Mathf.Sin(whine) + .078f * Mathf.Sin(2 * whine)
                        + .042f * Mathf.Sin(3 * whine) + .10f * Mathf.Sin(132 * phase);
                }
                float crank = 52 * phase + .30f * Mathf.Sin(3 * phase) + .09f * Mathf.Sin(11 * phase);
                float pulse = .26f * Mathf.Sin(2 * crank) + .19f * Mathf.Sin(4 * crank)
                    + .12f * Mathf.Sin(6 * crank) + .06f * Mathf.Sin(10 * crank);
                return pulse * (.86f + .10f * Mathf.Sin(crank) + .04f * Mathf.Sin(5 * phase))
                    + .08f * Mathf.Sin(3 * crank);
            });

        internal void UpdateEngine(RoadVehicle vehicle, float dt)
        {
            if (!vehicle.Powered) { StopEngine(); return; }
            bool electric = vehicle.Electric;
            AudioClip clip = electric ? motor : combustion;
            if (engine.clip != clip)
            {
                engine.clip = clip;
                engine.volume = 0;
                engine.pitch = .8f;
                engine.Play();
            }
            float load = Mathf.Abs(vehicle.Speed) / vehicle.TopSpeed;
            float target = electric ? .025f + .25f * load : .18f + .23f * load;
            engine.pitch = Mathf.MoveTowards(engine.pitch, .8f + load * (electric ? 1.9f : 1.55f), dt * 3.5f);
            engine.volume = Mathf.MoveTowards(engine.volume, target * combatGain, dt * 1.6f);
        }

        internal void StopEngine()
        {
            if (engine == null || engine.clip == null) return;
            engine.Stop();
            engine.clip = null;
        }

        internal void ReleaseEngine()
        {
            StopEngine();
            Object.Destroy(combustion);
            Object.Destroy(motor);
            Object.Destroy(rain.clip);
            Object.Destroy(wind.clip);
            Object.Destroy(thunder.clip);
        }

        private static AudioClip CreateGlassClip()
        {
            var rng = new System.Random(101);
            return CreateClip("GlassBreak", .34f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 14f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float chime = Mathf.Sin(t * 2f * Mathf.PI * 2650f) * .35f + Mathf.Sin(t * 2f * Mathf.PI * 4120f) * .25f;
                return (noise * .75f + chime) * env;
            });
        }

        private static AudioClip CreateClickClip() => CreateClip("SwitchClick", .045f, (t, u) =>
            Mathf.Sin(t * 2f * Mathf.PI * (t < .012f ? 1800f : 1100f)) * Mathf.Exp(-t * 95f));

        private static AudioClip CreateThudClip()
        {
            var rng = new System.Random(202);
            return CreateClip("DoorThud", .22f, (t, u) =>
            {
                float body = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(115f, 52f, u)) * Mathf.Exp(-t * 18f);
                float crack = ((float)(rng.NextDouble() * 2.0 - 1.0)) * Mathf.Exp(-t * 42f) * .35f;
                return body * .85f + crack;
            });
        }

        private static AudioClip CreateGeneratorClip() => CreateClip("GeneratorHum", .75f, (t, u) =>
        {
            float freq = Mathf.Lerp(45f, 118f, Mathf.SmoothStep(0f, 1f, u));
            float env = Mathf.Clamp01(u * 4f) * (1f - Mathf.SmoothStep(.75f, 1f, u));
            return (Mathf.Sin(t * 2f * Mathf.PI * freq) * .55f + Mathf.Sin(t * 2f * Mathf.PI * freq * 2f) * .28f) * env;
        });

        private static AudioClip CreatePhoneRingClip() => CreateClip("PhoneRing", .62f, (t, u) =>
        {
            float burst = (t < .26f || (t > .34f && t < .60f)) ? 1f : 0f;
            float ring = Mathf.Sin(t * 2f * Mathf.PI * 440f) * .45f + Mathf.Sin(t * 2f * Mathf.PI * 480f) * .45f;
            return ring * burst * (.7f + .3f * Mathf.Sin(t * 2f * Mathf.PI * 20f));
        });

        private static AudioClip CreateScrapeClip()
        {
            var rng = new System.Random(303);
            float lp = 0f;
            return CreateClip("PropScrape", .32f, (t, u) =>
            {
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * .78f + raw * .22f;
                float env = Mathf.Sin(u * Mathf.PI);
                return (lp * 1.4f + Mathf.Sin(t * 2f * Mathf.PI * 92f) * .25f) * env;
            });
        }

        private void PlayZombie(EnemyController enemy, AudioClip clip, float volume, bool attack)
        {
            Vector3 origin = enemy.transform.position + Vector3.up * .32f;
            if (ArenaCover.Blocks(session.Player.transform.position, origin)) volume *= .4f;
            float pitch = enemy.Definition.kind == EnemySettings.EnemyKind.Brute ? .79f : 1f;
            // Keep the first channel available for nearby attacks when an idle call overlaps.
            PlaySpatial(zombieVoices, origin, clip, volume, pitch * RandomPitch(.9f, 1.1f), attack ? 0 : 1);
        }

        private float RandomPitch(float min, float max) => Mathf.Lerp(min, max, (float)variation.NextDouble());

        private void PlaySpatial(Voice[] voices, Vector3 origin, AudioClip clip, float volume, float pitch, int firstChannel)
        {
            if (clip == null || !session.IsRunning) return;
            for (int i = firstChannel; i < voices.Length; i++)
            {
                var voice = voices[i];
                if (voice.Source.isPlaying) continue;
                voice.Origin = origin;
                PositionVoice(voice);
                voice.Source.clip = clip;
                voice.Source.pitch = pitch;
                voice.Source.volume = volume;
                voice.Source.Play();
                return;
            }
        }

        private void PositionVoice(Voice voice)
        {
            Vector3 player = session.Player.transform.position;
            // Use player-relative distance with the camera listener in all four views.
            voice.Source.transform.position = session.ArenaCamera != null
                ? session.ArenaCamera.transform.position + (voice.Origin - player) : voice.Origin;
        }

        internal void UpdatePositions()
        {
            foreach (var voice in zombieVoices)
                if (voice.Source.isPlaying) PositionVoice(voice);
            foreach (var voice in impactVoices)
                if (voice.Source.isPlaying) PositionVoice(voice);
        }
    }
}
