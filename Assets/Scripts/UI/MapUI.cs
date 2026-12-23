using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The dungeon map: one icon per room, revealed as the player explores. Clicking a visited room raises Fast Travel
/// Requested; when DungeonGenerator raises Fast Travelled the map marks the new room and raises Quit Menu Requested
/// so PlayerInputManager gives the controls back. It holds no reference to either.
/// </summary>
public class MapUI : MonoBehaviour
{
    [Tooltip("No fast travel during a fight (ScriptableObjects/Events/CombatState).")]
    [SerializeField] CombatStateSO combatState;
    [Tooltip("Raised with a room's position when it's clicked (ScriptableObjects/Events/FastTravelRequested).")]
    [SerializeField] Vector2EventChannelSO fastTravelRequested;
    [Tooltip("The player arrived in a room by fast travel: mark it (ScriptableObjects/Events/FastTravelled).")]
    [SerializeField] Vector2EventChannelSO fastTravelled;
    [Tooltip("Raised after arriving, to close the map and give the controls back (ScriptableObjects/Events/QuitMenuRequested).")]
    [SerializeField] VoidEventChannelSO quitMenuRequested;
    [SerializeField] float mapSpacing, hallwayOffset;
    [SerializeField] Color playerColor;
    [SerializeField] RectTransform map;
    [SerializeField] Sprite hallwaySprite;

    DungeonRoom[] roomList;
    readonly HashSet<Vector2> visited = new ();
    readonly Dictionary<Vector2, Button> buttons = new ();
    Dictionary<Vector2, Image> mapRooms;
    readonly Dictionary<Vector2, List<GameObject>> hallways = new ();
    Vector2 currentPosition;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        mapRooms = new ();
        // For the object's whole life: the map panel is hidden while closed but still tracks rooms.
        fastTravelled.Subscribe(OnFastTravelled);
    }

    void OnDestroy()
    {
        if (fastTravelled) fastTravelled.Unsubscribe(OnFastTravelled);
    }

    // Update is called once per frame
    void Update()
    {
        // Visited rooms are fast-travel buttons, except the one you're in, and none during a fight.
        bool canTravel = !(combatState && combatState.InCombat);
        foreach (var (position, button) in buttons)
            button.interactable = canTravel && position != currentPosition && visited.Contains(position);
    }

    /// <summary>A map room was clicked: ask DungeonGenerator to move the player there (it may refuse).</summary>
    void TravelTo(Vector2 position)
    {
        if (!visited.Contains(position) || position == currentPosition) return;
        fastTravelRequested.Raise(position);
    }

    /// <summary>Fast Travelled listener: mark the new room, then close the map and give the controls back.</summary>
    void OnFastTravelled(Vector2 position)
    {
        SetRoom(position);
        if (quitMenuRequested) quitMenuRequested.Raise();
    }

    void SetRoom(Vector2 position)
    {
        if (mapRooms.ContainsKey(currentPosition)) mapRooms[currentPosition].color = Color.white;
        currentPosition = position;
        visited.Add(position);
        mapRooms[currentPosition].gameObject.SetActive(true);
        if (hallways.TryGetValue(currentPosition, out List<GameObject> lines))
            foreach (GameObject line in lines) line.SetActive(true);   // a revealed room's exits show once visited
        mapRooms[currentPosition].color = playerColor;
    }

    public void OnRoomsCreated(DungeonRoom[] roomList)
    {
        if (roomList is null) throw new System.ArgumentNullException(nameof(roomList));
        this.roomList = roomList;
        Vector2 offset = new (roomList.Average(room => room.Position.x), roomList.Average(room => room.Position.y));
        
        foreach (DungeonRoom room in roomList)
        {
            GameObject roomImage = new GameObject(room.DungeonRoomLayout.name);
            roomImage.transform.SetParent(map);

            Image image = roomImage.AddComponent<Image>();
            image.sprite = room.DungeonRoomLayout.RoomIcon;
            image.SetNativeSize();
            image.rectTransform.localScale = Vector3.one;
            image.rectTransform.position = (room.Position - offset) * mapSpacing;
            // Unexplored rooms are hidden, except ones the layout reveals from the start (the boss room).
            bool revealed = room.DungeonRoomLayout.RevealOnMap;
            image.gameObject.SetActive(revealed);
            mapRooms.Add(room.Position, image);

            // Click a visited room to travel there.
            Button button = roomImage.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = false;
            ColorBlock colors = button.colors;   // look the same as before; just light up on hover
            colors.normalColor = colors.disabledColor = Color.white;
            colors.highlightedColor = colors.selectedColor = new Color(1f, 1f, 0.6f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.5f);
            button.colors = colors;
            Vector2 target = room.Position;
            button.onClick.AddListener(() => TravelTo(target));
            buttons.Add(room.Position, button);
            hallways[room.Position] = new List<GameObject>();

            foreach (Direction exit in room.Exits)
            {
                Vector2 linePosition = (room.Position + DungeonGenerator.DirectionToVector(exit) * hallwayOffset - offset) * mapSpacing;
                GameObject exitImage = new GameObject("Hallway");
                exitImage.transform.SetParent(image.transform);

                Image line = exitImage.AddComponent<Image>();
                line.sprite = hallwaySprite;
                line.SetNativeSize();
                line.rectTransform.localScale = Vector3.one;
                line.rectTransform.eulerAngles = new (0, 0, (int)exit % 2 == 0 ? 90 : 0);
                line.rectTransform.position = linePosition;
                line.raycastTarget = false;   // clicks go to the room button
                hallways[room.Position].Add(exitImage);
                if (revealed) exitImage.SetActive(false);   // just the icon until the player gets there
            }
        }

        SetRoom(roomList[0].Position);
    }

    public void ChangeRoom(Direction direction)
    {
        SetRoom(currentPosition + DungeonGenerator.DirectionToVector(direction));
    }
}
