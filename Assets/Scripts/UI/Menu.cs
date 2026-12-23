using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// One menu panel (inventory, crafting, map, pause...). UIManager opens and closes it; put menu-specific setup
/// and cleanup on its On Opened / On Closed events (in the inspector) or the Opened / Closed C# events (in code)
/// instead of in UIManager. A menu without this component gets one added the first time UIManager opens it.
/// </summary>
public class Menu : MonoBehaviour
{
    [Tooltip("Runs after the menu is shown: refresh its contents, pause, play a sound...")]
    [SerializeField] UnityEvent onOpened;
    [Tooltip("Runs after the menu is hidden: save choices, unpause...")]
    [SerializeField] UnityEvent onClosed;

    /// <summary>Raised after the menu is shown, for code that listens to one particular menu.</summary>
    public event System.Action Opened;
    /// <summary>Raised after the menu is hidden.</summary>
    public event System.Action Closed;

    public bool IsOpen => gameObject.activeSelf;

    /// <summary>Shows the menu, then runs its opened events. Called by UIManager.OpenMenu.</summary>
    public void Open()
    {
        gameObject.SetActive(true);
        onOpened?.Invoke();
        Opened?.Invoke();
    }

    /// <summary>Hides the menu, then runs its closed events. Does nothing if it's already closed. Called by UIManager.CloseMenu.</summary>
    public void Close()
    {
        if (!IsOpen) return;
        gameObject.SetActive(false);
        onClosed?.Invoke();
        Closed?.Invoke();
    }
}
