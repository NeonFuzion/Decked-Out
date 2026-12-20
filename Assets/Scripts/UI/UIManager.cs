using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] Button quitButton;
    [SerializeField] GameObject defaultMenu;
    [SerializeField] Transform bossBarParent;
    [SerializeField] UnityEvent onMenuOpened, onMenuClosed;

    GameObject menu;

    public Transform BossBarParent => bossBarParent;

    void Awake()
    {
        if (Instance) return;
        Instance = this;

        EventManager.OnMenuOpened.AddListener(OpenMenu);
    }

    void OnDestroy()
    {
        EventManager.OnMenuOpened.RemoveListener(OpenMenu);
        if (Instance == this) Instance = null;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!defaultMenu) return;
        OpenMenu(defaultMenu);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OpenMenu(GameObject menu)
    {
        if (menu is null) throw new System.ArgumentNullException(nameof(menu));
        if (this.menu) CloseMenu();
        this.menu = menu;
        menu.SetActive(true);
        onMenuOpened?.Invoke();
    }

    public void CloseMenu()
    {
        if (quitButton) quitButton.onClick.RemoveAllListeners();
        EventManager.OnUnfocusItem.Invoke();
        menu.SetActive(false);

        onMenuClosed?.Invoke();
    }
}
