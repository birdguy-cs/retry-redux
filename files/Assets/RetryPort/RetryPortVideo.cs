// RETRY port: Handheld.PlayFullScreenMovie only exists on mobile. On PC, play the same
// StreamingAssets video over the screen with VideoPlayer (click/key skips it).
using System.IO;
using UnityEngine;
#if !(UNITY_ANDROID || UNITY_IOS)
using UnityEngine.Video;
#endif

public static class RetryPortVideo
{
    public static void Play(string file, Color bg)
    {
#if UNITY_ANDROID || UNITY_IOS
        Handheld.PlayFullScreenMovie(file, bg, FullScreenMovieControlMode.CancelOnInput, FullScreenMovieScalingMode.AspectFill);
#else
        var cam = Camera.main ?? Object.FindObjectOfType<Camera>();
        if (cam == null) return;
        var go = new GameObject("RetryPortVideo");
        var vp = go.AddComponent<VideoPlayer>();
        vp.url = Path.Combine(Application.streamingAssetsPath, file);
        vp.renderMode = VideoRenderMode.CameraNearPlane;
        vp.targetCamera = cam;
        vp.aspectRatio = VideoAspectRatio.FitOutside;
        vp.audioOutputMode = RetryPortShots.Active ? VideoAudioOutputMode.None : VideoAudioOutputMode.Direct;
        vp.isLooping = false;
        vp.loopPointReached += p => Object.Destroy(go);
        vp.errorReceived += (p, m) => Object.Destroy(go);
        go.AddComponent<Skip>();
        Object.DontDestroyOnLoad(go);
        vp.Play();
#endif
    }

#if !(UNITY_ANDROID || UNITY_IOS)
    class Skip : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t > 0.5f && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) Destroy(gameObject);
        }
    }
#endif
}
