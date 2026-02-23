using System;
using System.Collections.Generic;
using UnityEngine;

namespace DemoSystem
{

    public class DemoTimeline : MonoBehaviour
    {
        [Serializable]
        public class Cue
        {
            public string id;
            public GameObject target;
            public float startSec;
            public float endSec = -1f;
            [NonSerialized] public bool started;
            [NonSerialized] public bool stopped;
        }

        public AudioSource music;
        public bool autoPlay = true;
        public bool autoLoop = true;
        public float loopAtSec = 480f;
        public List<Cue> cues = new();

        private double dspStart;
        private bool running;

        void Awake()
        {

            foreach (var c in cues)
            {
                if (c.target)
                {
                    c.target.SetActive(false);
                }
                else
                {
                    Debug.LogWarning($"[DemoTimeline] Cue '{c.id}' has no target GameObject!");
                }
            }
        }

        void Start()
        {
            if (autoPlay) PlayFromStart();
        }

        public void PlayFromStart()
        {
            if (!music)
            {
                Debug.LogError("DemoTimeline: music AudioSource not set.");
                return;
            }

            foreach (var c in cues)
            {
                c.started = false;
                c.stopped = false;
                if (c.target) c.target.SetActive(false);
            }

            dspStart = AudioSettings.dspTime + 0.10;
            music.Stop();
            music.PlayScheduled(dspStart);
            running = true;
        }

        void Update()
        {
            if (!running) return;

            if (Input.GetKeyDown(KeyCode.R))
            {
                PlayFromStart();
                return;
            }

            double t = AudioSettings.dspTime - dspStart;
            if (t < 0) return;

            float time = (float)t;

            if (autoLoop && time >= loopAtSec)
            {
                PlayFromStart();
                return;
            }

            for (int i = 0; i < cues.Count; i++)
            {
                var c = cues[i];
                if (!c.target) continue;

                if (!c.started && time >= c.startSec)
                {
                    c.target.SetActive(true);
                    c.started = true;
                }

                if (c.endSec >= 0f && c.started && !c.stopped && time >= c.endSec)
                {
                    c.target.SetActive(false);
                    c.stopped = true;
                }
            }
        }

        void OnGUI()
        {
            if (!running) return;

            double t = AudioSettings.dspTime - dspStart;
            float time = (t >= 0) ? (float)t : 0f;

            GUILayout.BeginArea(new Rect(10, 10, 400, 300));
            GUILayout.Label($"DemoTimeline: {time:F2}s", GUI.skin.box);
            GUILayout.Label($"Press R to restart", GUI.skin.label);

            int activeCount = 0;
            foreach (var c in cues)
            {
                if (c.started && !c.stopped)
                {
                    GUILayout.Label($">>> {c.id}");
                    activeCount++;
                }
            }
            GUILayout.Label($"Active: {activeCount} cues", GUI.skin.box);
            GUILayout.EndArea();
        }
    }
}
