using System.Collections;
using Grow.Core;
using Grow.UI;
using Grow.World;
using UnityEngine;

namespace Grow.Audio
{
    public class GrowAudioDirector : MonoBehaviour
    {
        [Header("Clips (auto-loaded from Assets/Audio)")]
        [SerializeField] AudioClip digClip;
        [SerializeField] AudioClip rustleClip;
        [SerializeField] AudioClip thunderClip;
        [SerializeField] AudioClip rainLoopClip;
        [SerializeField] AudioClip birdChirpClip;
        [SerializeField] AudioClip labMusicClip;
        [SerializeField] AudioClip gardenMusicClip;
        [SerializeField] AudioClip nutrientCollectClip;

        [Header("Volumes")]
        [SerializeField] float titleMusicVolume = 0.24f;
        [SerializeField] float gardenMusicVolume = 0.18f;
        [SerializeField] float battleMusicVolume = 0.22f;
        [SerializeField] float ambienceVolume = 0.3f;
        [SerializeField] float sfxVolume = 0.55f;
        [SerializeField] float digVolume = 0.5f;
        [SerializeField] float rustleVolume = 0.38f;
        [SerializeField] float thunderVolume = 0.65f;
        [SerializeField] float birdVolume = 0.28f;
        [SerializeField] float nutrientCollectVolume = 0.48f;

        [Header("Music")]
        [SerializeField] float musicCrossfadeDuration = 3.2f;
        [SerializeField] float dayNightFadeOutDuration = 2.2f;
        [SerializeField] float dayNightFadeInDuration = 2.4f;
        [SerializeField] float battleCrossfadeDuration = 0.7f;

        [Header("Timing")]
        [SerializeField] float rustleHeightStep = 0.18f;
        [SerializeField] float thunderMinInterval = 14f;
        [SerializeField] float thunderMaxInterval = 34f;
        [SerializeField] float birdMinInterval = 5f;
        [SerializeField] float birdMaxInterval = 14f;

        AudioSource musicSource;
        AudioSource ambienceSource;
        AudioSource sfxSource;
        EnvironmentController environment;
        DayNightCycle dayNight;

        float nextThunderTime;
        float nextBirdTime;
        float lastRustleHeight;
        Coroutine musicCrossfadeRoutine;
        bool musicTransitionInProgress;
        MusicBed pendingBed = MusicBed.None;
        float pendingVolume;
        float pendingFadeOut;
        float pendingFadeIn;
        bool gardenMusicActive;
        bool battleMusicActive;
        int activeBattleCount;
        bool lastIsNight;
        bool hasDayNightState;
        /// <summary>False on title / menus — rain, birds, dig SFX, etc. stay silent until seed placement.</summary>
        bool gameplayAudioEnabled;

        // Cached procedural / resolved clips
        AudioClip titleMusicResolved;
        AudioClip dayGardenResolved;
        AudioClip nightGardenResolved;
        AudioClip battleMusicResolved;

        enum MusicBed
        {
            None,
            Title,
            Day,
            Night,
            Battle
        }

        MusicBed currentBed = MusicBed.None;

        public static GrowAudioDirector Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadClips();
            CreateSources();
            environment = FindFirstObjectByType<EnvironmentController>();
            dayNight = FindFirstObjectByType<DayNightCycle>();
            ScheduleThunder();
            ScheduleBird();
        }

        /// <summary>0–1 progress while procedural beds are generated off the first frame.</summary>
        public float MusicPrewarmProgress { get; private set; }

        public bool IsMusicPrewarmComplete { get; private set; }

        void Start()
        {
            environment = FindFirstObjectByType<EnvironmentController>();
            dayNight = FindFirstObjectByType<DayNightCycle>();
            if (environment != null)
            {
                environment.WeatherChanged += OnWeatherChanged;
            }

            if (ShouldUseGardenMusic())
            {
                // Mid-run / auto-resume — still need beds, but no brand boot screen.
                StartCoroutine(PrewarmGameplayMusicClips(playTitleWhenReady: false));
                EnterGardenMusic();
            }
            else
            {
                // Title: no world SFX yet. Do NOT generate title music on this frame —
                // TitleMenuController shows a brand loading screen and drives PrewarmForTitleBoot.
                gameplayAudioEnabled = false;
                SilenceGameplayAmbience();
            }
        }

        /// <summary>
        /// Spreads heavy procedural clip generation across frames so the title stays responsive.
        /// Title music starts as soon as that bed is ready; day/night/battle finish in the background.
        /// </summary>
        public IEnumerator PrewarmForTitleBoot()
        {
            yield return PrewarmGameplayMusicClips(playTitleWhenReady: true);
        }

        /// <summary>
        /// Heavy procedural clips (~40–72s @ 44.1k) — one bed per frame to avoid a multi-second hitch.
        /// </summary>
        IEnumerator PrewarmGameplayMusicClips(bool playTitleWhenReady)
        {
            IsMusicPrewarmComplete = false;
            MusicPrewarmProgress = 0f;

            yield return null;
            _ = ResolveClip(MusicBed.Title);
            MusicPrewarmProgress = 0.28f;
            if (playTitleWhenReady && !gardenMusicActive)
            {
                PlayTitleMusic(immediate: true);
            }

            yield return null;
            _ = ResolveClip(MusicBed.Day);
            MusicPrewarmProgress = 0.55f;

            yield return null;
            _ = ResolveClip(MusicBed.Night);
            MusicPrewarmProgress = 0.78f;

            yield return null;
            _ = ResolveClip(MusicBed.Battle);
            MusicPrewarmProgress = 1f;
            IsMusicPrewarmComplete = true;
        }

        public void EnterGardenMusic()
        {
            gardenMusicActive = true;
            battleMusicActive = false;
            activeBattleCount = 0;
            EnableGameplayAudio();
            bool night = IsNightTime();
            lastIsNight = night;
            hasDayNightState = true;
            PlayBed(night ? MusicBed.Night : MusicBed.Day, gardenMusicVolume, immediate: musicSource == null || !musicSource.isPlaying);
        }

        public void EnterTitleMusic()
        {
            gardenMusicActive = false;
            battleMusicActive = false;
            activeBattleCount = 0;
            hasDayNightState = false;
            gameplayAudioEnabled = false;
            SilenceGameplayAmbience();
            PlayTitleMusic(immediate: false);
        }

        void EnableGameplayAudio()
        {
            if (gameplayAudioEnabled)
            {
                ApplyWeatherAmbience(environment != null && environment.IsRaining);
                return;
            }

            gameplayAudioEnabled = true;
            ApplyWeatherAmbience(environment != null && environment.IsRaining);
        }

        void SilenceGameplayAmbience()
        {
            if (ambienceSource != null && ambienceSource.isPlaying)
            {
                ambienceSource.Stop();
            }
        }

        /// <summary>Called when a root duel starts. Stacks so multi-fights keep battle music up.</summary>
        public void NotifyRootBattleStarted()
        {
            if (!gardenMusicActive)
            {
                return;
            }

            activeBattleCount++;
            if (activeBattleCount == 1)
            {
                battleMusicActive = true;
                PlayBed(MusicBed.Battle, battleMusicVolume, immediate: false, crossfadeOverride: battleCrossfadeDuration);
            }
        }

        /// <summary>Called when a root duel ends.</summary>
        public void NotifyRootBattleEnded()
        {
            if (!gardenMusicActive)
            {
                return;
            }

            activeBattleCount = Mathf.Max(0, activeBattleCount - 1);
            if (activeBattleCount > 0)
            {
                return;
            }

            battleMusicActive = false;
            bool night = IsNightTime();
            lastIsNight = night;
            hasDayNightState = true;
            PlayBed(night ? MusicBed.Night : MusicBed.Day, gardenMusicVolume, immediate: false, crossfadeOverride: battleCrossfadeDuration);
        }

        bool ShouldUseGardenMusic()
        {
            TitleMenuController titleMenu = FindFirstObjectByType<TitleMenuController>();
            return titleMenu == null || titleMenu.IsDismissed;
        }

        void PlayTitleMusic(bool immediate)
        {
            gardenMusicActive = false;
            PlayBed(MusicBed.Title, titleMusicVolume, immediate);
        }

        void PlayBed(MusicBed bed, float targetVolume, bool immediate, float crossfadeOverride = -1f)
        {
            AudioClip clip = ResolveClip(bed);
            if (clip == null)
            {
                if (bed != MusicBed.Title)
                {
                    Debug.LogWarning($"Grow: Music bed {bed} unavailable.");
                }

                return;
            }

            // Same bed already playing (and not mid-switch) — keep it.
            if (!musicTransitionInProgress
                && currentBed == bed
                && musicSource != null
                && musicSource.isPlaying
                && musicSource.clip == clip)
            {
                return;
            }

            float fadeOut = crossfadeOverride > 0f ? crossfadeOverride * 0.5f : dayNightFadeOutDuration;
            float fadeIn = crossfadeOverride > 0f ? crossfadeOverride * 0.5f : dayNightFadeInDuration;
            if (crossfadeOverride > 0f && bed == MusicBed.Battle)
            {
                fadeOut = battleCrossfadeDuration * 0.5f;
                fadeIn = battleCrossfadeDuration * 0.5f;
            }

            // If a transition is already running, queue the latest target (no interrupt cut).
            if (musicTransitionInProgress && !immediate)
            {
                pendingBed = bed;
                pendingVolume = targetVolume;
                pendingFadeOut = fadeOut;
                pendingFadeIn = fadeIn;
                return;
            }

            currentBed = bed;
            StartMusic(clip, targetVolume, immediate, fadeOut, fadeIn);
        }

        AudioClip ResolveClip(MusicBed bed)
        {
            switch (bed)
            {
                case MusicBed.Title:
                    titleMusicResolved ??= GrowProceduralGardenMusic.CreateTitleClip();
                    return titleMusicResolved;
                case MusicBed.Day:
                    if (dayGardenResolved == null || dayGardenResolved.name != "GardenDay_Runtime_v4")
                    {
                        dayGardenResolved = GrowProceduralGardenMusic.CreateDayClip();
                    }

                    return dayGardenResolved;
                case MusicBed.Night:
                    if (nightGardenResolved == null || nightGardenResolved.name != "GardenNight_Runtime_v2")
                    {
                        nightGardenResolved = GrowProceduralGardenMusic.CreateNightClip();
                    }

                    return nightGardenResolved;
                case MusicBed.Battle:
                    if (battleMusicResolved == null || battleMusicResolved.name != "GardenBattle_Runtime_v2")
                    {
                        battleMusicResolved = GrowProceduralGardenMusic.CreateBattleClip();
                    }

                    return battleMusicResolved;
                default:
                    return null;
            }
        }

        bool IsNightTime()
        {
            dayNight ??= FindFirstObjectByType<DayNightCycle>();
            if (dayNight == null)
            {
                return false;
            }

            float t = dayNight.TimeOfDay;
            // Align with HUD: night at ends of the day cycle.
            return t < 0.22f || t >= 0.8f;
        }

        void StartMusic(AudioClip clip, float targetVolume, bool immediate, float fadeOutDuration = -1f, float fadeInDuration = -1f)
        {
            if (musicSource == null || clip == null)
            {
                return;
            }

            if (immediate || !musicSource.isPlaying)
            {
                if (musicCrossfadeRoutine != null)
                {
                    StopCoroutine(musicCrossfadeRoutine);
                    musicCrossfadeRoutine = null;
                }

                musicTransitionInProgress = false;
                pendingBed = MusicBed.None;
                musicSource.clip = clip;
                musicSource.volume = targetVolume;
                musicSource.loop = true;
                musicSource.Play();
                return;
            }

            // Never interrupt a fade mid-way — PlayBed queues the next bed instead.
            if (musicCrossfadeRoutine != null || musicTransitionInProgress)
            {
                return;
            }

            float outDur = fadeOutDuration > 0f ? fadeOutDuration : dayNightFadeOutDuration;
            float inDur = fadeInDuration > 0f ? fadeInDuration : dayNightFadeInDuration;
            musicCrossfadeRoutine = StartCoroutine(SequentialFadeMusic(clip, targetVolume, outDur, inDur));
        }

        /// <summary>
        /// Fully fade current track to silence, then swap, then fade the next in.
        /// No overlap — night never starts until day has finished fading out (and vice versa).
        /// </summary>
        IEnumerator SequentialFadeMusic(AudioClip nextClip, float targetVolume, float fadeOutDuration, float fadeInDuration)
        {
            musicTransitionInProgress = true;
            float outDur = Mathf.Max(0.15f, fadeOutDuration);
            float inDur = Mathf.Max(0.15f, fadeInDuration);
            float startVolume = musicSource.volume;
            float elapsed = 0f;

            // 1) Fade out completely
            while (elapsed < outDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / outDur);
                // Smooth ease-out so it doesn't feel like a cut near zero.
                t = t * t * (3f - 2f * t);
                musicSource.volume = Mathf.Lerp(startVolume, 0f, t);
                yield return null;
            }

            musicSource.volume = 0f;
            musicSource.Stop();

            // 2) Only now start the next bed from silence
            musicSource.clip = nextClip;
            musicSource.loop = true;
            musicSource.volume = 0f;
            musicSource.Play();

            // 3) Fade in
            elapsed = 0f;
            while (elapsed < inDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / inDur);
                t = t * t * (3f - 2f * t);
                musicSource.volume = Mathf.Lerp(0f, targetVolume, t);
                yield return null;
            }

            musicSource.volume = targetVolume;
            musicCrossfadeRoutine = null;
            musicTransitionInProgress = false;

            // Play any bed that was requested while we were transitioning (e.g. day→night→day).
            if (pendingBed != MusicBed.None)
            {
                MusicBed next = pendingBed;
                float vol = pendingVolume > 0f ? pendingVolume : gardenMusicVolume;
                float fo = pendingFadeOut > 0f ? pendingFadeOut : dayNightFadeOutDuration;
                float fi = pendingFadeIn > 0f ? pendingFadeIn : dayNightFadeInDuration;
                pendingBed = MusicBed.None;

                if (next != currentBed || musicSource.clip != ResolveClip(next))
                {
                    currentBed = next;
                    AudioClip queued = ResolveClip(next);
                    if (queued != null)
                    {
                        musicCrossfadeRoutine = StartCoroutine(SequentialFadeMusic(queued, vol, fo, fi));
                        yield break;
                    }
                }
            }
        }

        void OnDestroy()
        {
            if (environment != null)
            {
                environment.WeatherChanged -= OnWeatherChanged;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            PollTitleDismissedForGardenMusic();
            UpdateDayNightMusic();
            UpdateWeatherSfx();
        }

        void UpdateDayNightMusic()
        {
            if (!gardenMusicActive || battleMusicActive)
            {
                return;
            }

            bool night = IsNightTime();
            if (!hasDayNightState)
            {
                lastIsNight = night;
                hasDayNightState = true;
                return;
            }

            if (night == lastIsNight)
            {
                return;
            }

            lastIsNight = night;
            // Sequential fade: current bed fully out, then the other bed in.
            PlayBed(night ? MusicBed.Night : MusicBed.Day, gardenMusicVolume, immediate: false);
        }

        void UpdateWeatherSfx()
        {
            if (!gameplayAudioEnabled || environment == null)
            {
                return;
            }

            if (environment.IsRaining)
            {
                if (Time.time >= nextThunderTime)
                {
                    PlayThunder();
                    ScheduleThunder();
                }
            }
            else if (Time.time >= nextBirdTime)
            {
                PlayBirdChirp();
                ScheduleBird();
            }
        }

        void PollTitleDismissedForGardenMusic()
        {
            if (gardenMusicActive)
            {
                return;
            }

            TitleMenuController titleMenu = FindFirstObjectByType<TitleMenuController>();
            if (titleMenu != null && titleMenu.IsDismissed)
            {
                EnterGardenMusic();
            }
        }

        void LoadClips()
        {
            digClip ??= LoadClip("dig");
            rustleClip ??= LoadClip("rustle");
            thunderClip ??= LoadClip("thunder");
            rainLoopClip ??= LoadClip("rain_loop");
            birdChirpClip ??= LoadClip("bird_chirp");
            labMusicClip ??= LoadClip("lab_music");
            gardenMusicClip ??= LoadClip("garden_music");
            nutrientCollectClip ??= LoadClip("nutrient_collect");
        }

        static AudioClip LoadClip(string clipName)
        {
            return Resources.Load<AudioClip>($"Audio/{clipName}");
        }

        void CreateSources()
        {
            musicSource = CreateSource("Music", loop: true, volume: titleMusicVolume);
            ambienceSource = CreateSource("Ambience", loop: true, volume: ambienceVolume);
            sfxSource = CreateSource("Sfx", loop: false, volume: sfxVolume);
        }

        AudioSource CreateSource(string sourceName, bool loop, float volume)
        {
            GameObject sourceObject = new(sourceName);
            sourceObject.transform.SetParent(transform, false);
            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = 0f;
            return source;
        }

        public void OnWeatherChanged(bool raining)
        {
            if (!gameplayAudioEnabled)
            {
                SilenceGameplayAmbience();
                return;
            }

            ApplyWeatherAmbience(raining);
        }

        void ApplyWeatherAmbience(bool raining)
        {
            if (!gameplayAudioEnabled)
            {
                SilenceGameplayAmbience();
                return;
            }

            if (raining)
            {
                if (rainLoopClip != null)
                {
                    ambienceSource.clip = rainLoopClip;
                    ambienceSource.volume = ambienceVolume;
                    if (!ambienceSource.isPlaying)
                    {
                        ambienceSource.Play();
                    }
                }

                ScheduleThunder();
            }
            else
            {
                if (ambienceSource.isPlaying)
                {
                    ambienceSource.Stop();
                }

                ScheduleBird();
            }
        }

        public void PlayDig()
        {
            if (!gameplayAudioEnabled)
            {
                return;
            }

            PlayOneShot(sfxSource, digClip, digVolume);
        }

        float nextNutrientSfxTime;

        public void PlayNutrientCollect()
        {
            if (!gameplayAudioEnabled)
            {
                return;
            }

            // Rapid multi-picks (e.g. root through a cluster) would stack into one huge beep.
            if (Time.unscaledTime < nextNutrientSfxTime)
            {
                return;
            }

            nextNutrientSfxTime = Time.unscaledTime + 0.09f;
            PlayOneShot(sfxSource, nutrientCollectClip, nutrientCollectVolume * 0.85f);
        }

        public void PlayRustleForGrowth(float stemHeight)
        {
            if (!gameplayAudioEnabled || rustleClip == null)
            {
                return;
            }

            if (stemHeight - lastRustleHeight < rustleHeightStep)
            {
                return;
            }

            lastRustleHeight = stemHeight;
            PlayOneShot(sfxSource, rustleClip, rustleVolume);
        }

        /// <summary>Bushy rustle when the player deals root-battle damage.</summary>
        public void PlayRootBattleAttack()
        {
            if (!gameplayAudioEnabled || sfxSource == null)
            {
                return;
            }

            if (rustleClip != null)
            {
                sfxSource.pitch = Random.Range(0.95f, 1.28f);
                sfxSource.PlayOneShot(rustleClip, Mathf.Clamp01(rustleVolume * 1.45f));
                sfxSource.pitch = 1f;
                return;
            }

            PlayOneShot(sfxSource, EnsureBattleRustleClip(), 0.55f);
        }

        /// <summary>Higher "wurromp" when the player takes root-battle damage.</summary>
        public void PlayRootBattleHit()
        {
            if (!gameplayAudioEnabled || sfxSource == null)
            {
                return;
            }

            AudioClip womp = EnsureBattleWompClip();
            if (womp == null)
            {
                return;
            }

            sfxSource.pitch = Random.Range(1.02f, 1.18f);
            sfxSource.PlayOneShot(womp, 0.82f);
            sfxSource.pitch = 1f;
        }

        /// <summary>Dry tick when defense shrugs an attack.</summary>
        public void PlayRootBattleMiss()
        {
            if (!gameplayAudioEnabled || sfxSource == null)
            {
                return;
            }

            AudioClip miss = EnsureBattleMissClip();
            if (miss == null)
            {
                return;
            }

            sfxSource.pitch = Random.Range(1.05f, 1.35f);
            sfxSource.PlayOneShot(miss, 0.28f);
            sfxSource.pitch = 1f;
        }

        static AudioClip battleRustleClip;
        static AudioClip battleWompClip;
        static AudioClip battleMissClip;

        static AudioClip EnsureBattleRustleClip()
        {
            if (battleRustleClip != null)
            {
                return battleRustleClip;
            }

            battleRustleClip = BuildNoiseBurst("RootBattleRustle", 0.14f, 900f, 0.55f, 0.35f);
            return battleRustleClip;
        }

        static AudioClip EnsureBattleWompClip()
        {
            if (battleWompClip != null)
            {
                return battleWompClip;
            }

            const int sampleRate = 22050;
            const float duration = 0.2f;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float u = t / duration;
                float env = Mathf.Exp(-t * 11f) * (0.55f + 0.45f * Mathf.Exp(-Mathf.Abs(u - 0.12f) * 18f));
                float pitchDrop = Mathf.Lerp(280f, 140f, Mathf.SmoothStep(0f, 1f, u));
                float wobble = 1f + 0.08f * Mathf.Sin(2f * Mathf.PI * 18f * t);
                float tone = Mathf.Sin(2f * Mathf.PI * pitchDrop * wobble * t);
                float harmonic = Mathf.Sin(2f * Mathf.PI * pitchDrop * 2.05f * t) * 0.28f;
                float air = Mathf.Sin(2f * Mathf.PI * pitchDrop * 3.1f * t) * 0.1f * env;
                samples[i] = (tone + harmonic + air) * env * 0.95f;
            }

            battleWompClip = AudioClip.Create("RootBattleWurromp", count, 1, sampleRate, false);
            battleWompClip.SetData(samples, 0);
            return battleWompClip;
        }

        static AudioClip EnsureBattleMissClip()
        {
            if (battleMissClip != null)
            {
                return battleMissClip;
            }

            battleMissClip = BuildNoiseBurst("RootBattleMiss", 0.07f, 1400f, 0.25f, 0.9f);
            return battleMissClip;
        }

        static AudioClip BuildNoiseBurst(string name, float duration, float filterHz, float volume, float airiness)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(32, Mathf.CeilToInt(sampleRate * duration));
            float[] samples = new float[count];
            float prev = 0f;
            float alpha = Mathf.Clamp01(filterHz / (filterHz + sampleRate * 0.5f));
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float env = Mathf.Exp(-t * (6f + airiness * 8f)) * (1f - t * 0.35f);
                float n = Random.Range(-1f, 1f);
                prev = prev + alpha * (n - prev);
                float mixed = Mathf.Lerp(n, prev, 0.65f);
                samples[i] = mixed * env * volume;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void ResetRustleTracking()
        {
            lastRustleHeight = 0f;
        }

        void PlayThunder()
        {
            if (!gameplayAudioEnabled)
            {
                return;
            }

            PlayOneShot(sfxSource, thunderClip, thunderVolume);
        }

        void PlayBirdChirp()
        {
            if (!gameplayAudioEnabled)
            {
                return;
            }

            PlayOneShot(sfxSource, birdChirpClip, birdVolume * Random.Range(0.75f, 1.1f));
        }

        void ScheduleThunder()
        {
            nextThunderTime = Time.time + Random.Range(thunderMinInterval, thunderMaxInterval);
        }

        void ScheduleBird()
        {
            nextBirdTime = Time.time + Random.Range(birdMinInterval, birdMaxInterval);
        }

        static void PlayOneShot(AudioSource source, AudioClip clip, float volume)
        {
            if (source == null || clip == null)
            {
                return;
            }

            source.PlayOneShot(clip, volume);
        }
    }
}
