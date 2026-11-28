using UnityEngine;
using Unity.Netcode;

public enum DragonType
{
    FireDragon,
    WindDragon,
    EarthDragon,
    WaterDragon
}

[RequireComponent(typeof(SpriteRenderer))]
public class DragonController : NetworkBehaviour
{
    [Header("Dragon Sprites")]
    [SerializeField] private Sprite fireDragonSprite;
    [SerializeField] private Sprite windDragonSprite;
    [SerializeField] private Sprite earthDragonSprite;
    [SerializeField] private Sprite waterDragonSprite;

    private SpriteRenderer spriteRenderer;

    private NetworkVariable<DragonType> dragonType =
        new NetworkVariable<DragonType>(
            DragonType.FireDragon,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public DragonType CurrentDragonType => dragonType.Value;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetDragonType(DragonType type)
    {
        if (IsSpawned && !IsServer)
            return;

        dragonType.Value = type;
        UpdateSprite(type);
    }

    public override void OnNetworkSpawn()
    {
        dragonType.OnValueChanged += OnDragonTypeChanged;
        UpdateSprite(dragonType.Value);
    }

    public override void OnNetworkDespawn()
    {
        dragonType.OnValueChanged -= OnDragonTypeChanged;
    }

    private void OnDragonTypeChanged(
        DragonType previousType,
        DragonType newType)
    {
        UpdateSprite(newType);
    }

    private void UpdateSprite(DragonType type)
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        Sprite newSprite = null;

        switch (type)
        {
            case DragonType.FireDragon:
                newSprite = fireDragonSprite;
                break;

            case DragonType.WindDragon:
                newSprite = windDragonSprite;
                break;

            case DragonType.EarthDragon:
                newSprite = earthDragonSprite;
                break;

            case DragonType.WaterDragon:
                newSprite = waterDragonSprite;
                break;
        }

        if (newSprite != null)
            spriteRenderer.sprite = newSprite;
    }
}