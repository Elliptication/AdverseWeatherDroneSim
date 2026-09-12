using UnityEngine;

public class PowerManagement : MonoBehaviour
{
	[Header("Power Settings")]
	[SerializeField] private float initialPower = 100f;
	[SerializeField] private float baseLossRatePerSecond = 1f;
	[SerializeField] private AnimationCurve forwardSpeedLossMultiplier = AnimationCurve.Linear(0f, 1f, 30f, 2f);
	private bool isDrainActive = false;

	[Header("Optional References")]
	[SerializeField] private Rigidbody targetRigidbody;

	private float currentPower;
	private bool infinitePower = false;

	private void Awake()
	{
		if (targetRigidbody == null)
		{
			targetRigidbody = GetComponent<Rigidbody>();
		}
		currentPower = Mathf.Max(0f, initialPower);
	}

	private void Update()
	{
		if (infinitePower || !isDrainActive) return;

		float forwardSpeed = 0f;
		if (targetRigidbody != null)
		{
			Vector3 velocity = targetRigidbody.linearVelocity;
			forwardSpeed = Mathf.Abs(Vector3.Dot(transform.forward, velocity));
		}

		float multiplier = forwardSpeedLossMultiplier != null ? forwardSpeedLossMultiplier.Evaluate(forwardSpeed) : 1f;
		float drainAmount = baseLossRatePerSecond * multiplier * Time.deltaTime;
		Drain(drainAmount);
	}

	public float GetCurrentPower()
	{
		if(infinitePower)
			return Mathf.Infinity;
		return currentPower;
	}

	public void DisableDrain()
	{
		isDrainActive = false;
	}

	public void EnableDrain() 
	{
		isDrainActive = true;
	}

	public void ResetPower()
	{
		currentPower = Mathf.Max(0f, initialPower);
	}

	public void Drain(float amount)
	{
		if (infinitePower || amount <= 0f) return;
		currentPower = Mathf.Max(0f, currentPower - amount);
	}

	public void GiveInfinitePower(bool enabled)
	{
		infinitePower = enabled;
	}
}


