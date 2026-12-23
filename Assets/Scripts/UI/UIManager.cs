using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Keeps one menu open at a time: opening a menu closes the current one first. The menus themselves are Menu
/// components, which do the showing, hiding and any menu-specific handling. Opened through the Menu Opened
/// channel or by buttons calling OpenMenu / CloseMenu (UnityEvents in the scenes). One per scene.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Tooltip("Opens the menu it carries (ScriptableObjects/Events/MenuOpened).")]
    [SerializeField] GameObjectEventChannelSO menuOpened;
    [Tooltip("Raised when a menu closes, so no item card is left showing (ScriptableObjects/Events/UnfocusItem).")]
    [SerializeField] VoidEventChannelSO unfocusItem;
    [SerializeField] Button quitButton;
    [SerializeField] Menu defaultMenu;
    [Tooltip("Run after any menu opens or closes (handling shared by every menu). Per-menu handling goes on the Menu.")]
    [SerializeField] UnityEvent onMenuOpened, onMenuClosed;

    Menu currentMenu;

    void Awake()
    {
        menuOpened.Subscribe(OpenMenu);
    }

    void OnDestroy()
    {
        if (menuOpened) menuOpened.Unsubscribe(OpenMenu);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!defaultMenu) return;
        OpenMenu(defaultMenu);
    }

    public void OpenMenu(GameObject menuObject)
    {
        Menu menu = menuObject.GetComponent<Menu>();
        if (!menu) return;

        OpenMenu(menu);
    }

    /// <summary>
    /// Closes the current menu, then opens <paramref name="menu"/> through its Menu component.
    /// Takes the GameObject so the scenes' button UnityEvents and the Menu Opened channel keep working.
    /// </summary>
    public void OpenMenu(Menu menu)
    {
        if (menu is null) throw new System.ArgumentNullException(nameof(menu));
        if (currentMenu) CloseMenu();
        currentMenu = menu;
        menu.Open();
        onMenuOpened?.Invoke();
    }

    /// <summary>Closes the current menu through its Menu component. Does nothing if no menu is open.</summary>
    public void CloseMenu()
    {
        if (!currentMenu) return;
        if (quitButton) quitButton.onClick.RemoveAllListeners();
        if (unfocusItem) unfocusItem.Raise();
        Menu closing = currentMenu;
        currentMenu = null;
        closing.Close();
        onMenuClosed?.Invoke();
    }
}
