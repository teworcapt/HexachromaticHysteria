
using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using TMPro;

public class PlayerSkill : NetworkBehaviour
{
    [Header("Skill Settings")]
    [SerializeField] private SkillBullet skillBulletPrefab;
    [SerializeField] private float cooldownDuration = 5f;

    [Header("UI")]
    [SerializeField] private Button skillButton;
    [SerializeField] private TMP_Text cooldownText;

    private EnemyHealth targetEnemy;

    private NetworkVariable<double> cooldownEndTime =
        new NetworkVariable<double>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public override void OnNetworkSpawn()
    {
        FindSkillUI();

        if (skillButton != null)
        {
            skillButton.onClick.RemoveListener(UseSkill);
            skillButton.onClick.AddListener(UseSkill);
            skillButton.interactable = IsOwner;
        }

        if (cooldownText != null)
            cooldownText.gameObject.SetActive(IsOwner);
    }

    public override void OnNetworkDespawn()
    {
        if (skillButton != null)
            skillButton.onClick.RemoveListener(UseSkill);
    }

    private void FindSkillUI()
    {
        if (!IsOwner)
            return;

        string buttonName =
            OwnerClientId == NetworkManager.ServerClientId
                ? "SkillButton_P1"
                : "SkillButton_P2";

        string textName =
            OwnerClientId == NetworkManager.ServerClientId
                ? "SkillCooldownText_P1"
                : "SkillCooldownText_P2";

        GameObject buttonObject = GameObject.Find(buttonName);
        GameObject textObject = GameObject.Find(textName);

        if (buttonObject != null)
            skillButton = buttonObject.GetComponent<Button>();

        if (textObject != null)
            cooldownText = textObject.GetComponent<TMP_Text>();

        if (skillButton == null)
            Debug.LogWarning("[PlayerSkill] Skill button not found: " + buttonName);

        if (cooldownText == null)
            Debug.LogWarning("[PlayerSkill] Cooldown text not found: " + textName);
    }

    private void Update()
    {
        if (!IsOwner || !IsSpawned)
            return;

        UpdateCooldownUI();
    }

    public void SetTargetEnemy(EnemyHealth enemy)
    {
        if (!IsServer)
            return;

        targetEnemy = enemy;
    }

    public void UseSkill()
    {
        if (!IsOwner || !IsSpawned)
            return;

        if (NetworkManager.Singleton == null)
            return;

        double currentTime = NetworkManager.Singleton.ServerTime.Time;

        if (currentTime < cooldownEndTime.Value)
            return;

        RequestSkillServerRpc();
    }

    [Rpc(SendTo.Server)]
    private void RequestSkillServerRpc()
    {
        if (!IsServer || !IsSpawned)
            return;

        double currentTime = NetworkManager.Singleton.ServerTime.Time;

        if (currentTime < cooldownEndTime.Value)
            return;

        if (targetEnemy == null || !targetEnemy.IsSpawned)
            return;

        if (skillBulletPrefab == null)
        {
            Debug.LogError("[PlayerSkill] Skill Bullet Prefab is not assigned!");
            return;
        }

        cooldownEndTime.Value = currentTime + cooldownDuration;

        SkillBullet bullet = Instantiate(
            skillBulletPrefab,
            transform.position,
            Quaternion.identity
        );

        NetworkObject bulletNetworkObject =
            bullet.GetComponent<NetworkObject>();

        if (bulletNetworkObject == null)
        {
            Destroy(bullet.gameObject);
            return;
        }

        bulletNetworkObject.Spawn(true);
        bullet.Launch(targetEnemy);
    }

    private void UpdateCooldownUI()
    {
        if (skillButton == null)
            return;

        double currentTime = NetworkManager.Singleton.ServerTime.Time;

        float remaining = Mathf.Max(
            0f,
            (float)(cooldownEndTime.Value - currentTime)
        );

        skillButton.interactable = remaining <= 0f;

        if (cooldownText != null)
        {
            cooldownText.text = remaining > 0f
                ? remaining.ToString("0.0") + "s"
                : "SKILL";
        }
    }
}
