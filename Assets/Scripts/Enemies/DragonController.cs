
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
    [Header("Dragon Appearance")]
    [SerializeField] private Color fireColor = new Color(1f, 0.25f, 0.08f);
    [SerializeField] private Color windColor = new Color(0.2f, 0.8f, 0.25f);
    [SerializeField] private Color earthColor = new Color(0.55f, 0.35f, 0.2f);
    [SerializeField] private Color waterColor = new Color(0.1f, 0.3f, 1f);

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

    public override void OnNetworkSpawn()
    {
        dragonType.OnValueChanged += OnDragonTypeChanged;
        UpdateDragonColor(dragonType.Value);
    }

    public override void OnNetworkDespawn()
    {
        dragonType.OnValueChanged -= OnDragonTypeChanged;
    }

    public void SetDragonType(DragonType newType)
    {
        if (!IsServer)
            return;

        dragonType.Value = newType;
        UpdateDragonColor(newType);
    }

    private void OnDragonTypeChanged(
        DragonType previousType,
        DragonType newType)
    {
        UpdateDragonColor(newType);
    }

    private void UpdateDragonColor(DragonType type)
    {
        if (spriteRenderer == null)
            return;

        switch (type)
        {
            case DragonType.FireDragon:
                spriteRenderer.color = fireColor;
                break;

            case DragonType.WindDragon:
                spriteRenderer.color = windColor;
                break;

            case DragonType.EarthDragon:
                spriteRenderer.color = earthColor;
                break;

            case DragonType.WaterDragon:
                spriteRenderer.color = waterColor;
                break;
        }
    }
}
