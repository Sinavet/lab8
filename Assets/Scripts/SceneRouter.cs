using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SceneRouter : MonoBehaviour
{
    public bool Busy { get; private set; }
    public float Progress { get; private set; }
    public string Error { get; private set; }

    public void Load(string sceneName)
    {
        if (Busy)
            return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Error = $"Сцена {sceneName} отсутствует в списке сборки.";
            return;
        }
        Busy = true;
        Progress = 0f;
        Error = null;
        StartCoroutine(LoadRoutine(sceneName));
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        AsyncOperation load;
        try
        {
            load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }
        catch (Exception error)
        {
            load = null;
            Error = error.Message;
        }

        if (load == null)
        {
            Error ??= "Не удалось начать загрузку.";
            Busy = false;
            yield break;
        }

        GameSession.Instance.SetPaused(false);
        while (!load.isDone)
        {
            Progress = Mathf.Clamp01(load.progress / .9f);
            yield return null;
        }
        Progress = 1f;
        Busy = false;
    }
}
