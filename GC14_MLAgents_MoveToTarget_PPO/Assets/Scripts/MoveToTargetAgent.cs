
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine.InputSystem;

public class MoveToTargetAgent : Agent
{
	private bool episodeEnding;

	[Header("References")]
	[SerializeField] private Transform target;

	[Header("Movement")]
	[SerializeField] private float moveForce = 10f;
	[SerializeField] private float maxSpeed = 5f;

	[Header("Spawn Area")]
	[SerializeField] private float spawnRange = 4f;

	[Header("Reward")]
	[SerializeField] private float targetReward = 1f;
	[SerializeField] private float fallPenalty = -1f;
	[SerializeField] private float stepPenalty = -0.001f;

	private Rigidbody rb;

	public override void Initialize()
	{
		rb = GetComponent<Rigidbody>();
	}

	public override void OnEpisodeBegin()
	{
		episodeEnding = false;

		rb.linearVelocity = Vector3.zero;
		rb.angularVelocity = Vector3.zero;

		Vector3 spawnPosition = new Vector3(
			Random.Range(-spawnRange, spawnRange),
			1f,
			Random.Range(-spawnRange, spawnRange)
		);

		rb.position = transform.parent != null
			? transform.parent.TransformPoint(spawnPosition)
			: spawnPosition;

		target.localPosition = new Vector3(
			Random.Range(-spawnRange, spawnRange),
			0.75f,
			Random.Range(-spawnRange, spawnRange)
		);
	}

	public override void CollectObservations(VectorSensor sensor)
	{
		Vector3 toTarget =
			target.localPosition - transform.localPosition;

		float maxDistance = spawnRange * 2f * 1.414f;

		Vector3 direction = toTarget.normalized;

		sensor.AddObservation(direction.x);
		sensor.AddObservation(direction.z);

		sensor.AddObservation(
			Mathf.Clamp01(toTarget.magnitude / maxDistance)
		);

		sensor.AddObservation(
			Mathf.Clamp(rb.linearVelocity.x / maxSpeed, -1f, 1f)
		);

		sensor.AddObservation(
			Mathf.Clamp(rb.linearVelocity.z / maxSpeed, -1f, 1f)
		);
	}

	public override void OnActionReceived(ActionBuffers actions)
	{
		if (episodeEnding)
		{
			return;
		}

		float moveX =
			Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);

		float moveZ =
			Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);

		Vector3 movement = new Vector3(moveX, 0f, moveZ);

		rb.AddForce(
			movement * moveForce,
			ForceMode.Force
		);

		Vector3 horizontalVelocity = new Vector3(
			rb.linearVelocity.x,
			0f,
			rb.linearVelocity.z
		);

		if (horizontalVelocity.magnitude > maxSpeed)
		{
			horizontalVelocity =
				horizontalVelocity.normalized * maxSpeed;

			rb.linearVelocity = new Vector3(
				horizontalVelocity.x,
				rb.linearVelocity.y,
				horizontalVelocity.z
			);
		}

		AddReward(stepPenalty);

		if (transform.localPosition.y < -1f)
		{
			episodeEnding = true;
			AddReward(fallPenalty);
			EndEpisode();
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!episodeEnding && other.CompareTag("Target"))
		{
			episodeEnding = true;
			AddReward(targetReward);
			EndEpisode();
		}
	}

	public override void Heuristic(in ActionBuffers actionsOut)
	{
		ActionSegment<float> actions =
			actionsOut.ContinuousActions;

		float horizontal = 0f;
		float vertical = 0f;

		if (Keyboard.current != null)
		{
			if (Keyboard.current.aKey.isPressed ||
				Keyboard.current.leftArrowKey.isPressed)
			{
				horizontal = -1f;
			}

			if (Keyboard.current.dKey.isPressed ||
				Keyboard.current.rightArrowKey.isPressed)
			{
				horizontal = 1f;
			}

			if (Keyboard.current.sKey.isPressed ||
				Keyboard.current.downArrowKey.isPressed)
			{
				vertical = -1f;
			}

			if (Keyboard.current.wKey.isPressed ||
				Keyboard.current.upArrowKey.isPressed)
			{
				vertical = 1f;
			}
		}

		actions[0] = horizontal;
		actions[1] = vertical;
	}
}
