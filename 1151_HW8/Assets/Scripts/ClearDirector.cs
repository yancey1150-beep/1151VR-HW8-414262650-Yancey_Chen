using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ClearDirector : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private float inputDelay = 0.15f;

    private float elapsed;
    private bool isLoading;

    private void Update()
    {
        if (isLoading) return;

        elapsed += Time.unscaledDeltaTime;
        if (elapsed < inputDelay) return;

        if (IsClicked())
        {
            isLoading = true;
            SceneManager.LoadScene(gameSceneName);
        }
    }

    private static bool IsClicked()
    {
#if ENABLE_INPUT_SYSTEM
        bool mouseClick = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool touchTap = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        return mouseClick || touchTap;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
