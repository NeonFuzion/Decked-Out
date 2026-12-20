using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemObject : MonoBehaviour
{
    [SerializeField] ItemSO item;

    Transform player;
    LayerMask playerLayer;

    bool chase;

    public ItemSO Item { get => item; }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (!chase) return;
        if (!player)
        {
            Collider2D col = Physics2D.OverlapCircle(transform.position, 3, playerLayer);
            if (!col) return;

            player = col.transform;
        }
        transform.Translate((player.position - transform.position).normalized * Time.deltaTime * 10);

        if (!Physics2D.OverlapCircle(transform.position, 0.1f, playerLayer)) return;
        chase = false;
    }

    void DestroyOnRoomChange() => Destroy(gameObject);

    void OnDestroy()
    {
        EventManager.OnRoomChanged.RemoveListener(DestroyOnRoomChange);
    }

    public void Instantiate(ItemSO item)
    {
        if (item is null) throw new System.ArgumentNullException(nameof(item));
        this.item = item;

        GetComponent<SpriteRenderer>().sprite = item.Sprite;
        EventManager.OnRoomChanged.AddListener(DestroyOnRoomChange);
        playerLayer = LayerMask.GetMask("Player");
        chase = true;
    }
}