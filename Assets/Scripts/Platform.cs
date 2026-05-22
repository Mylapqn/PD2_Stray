using UnityEngine;

public class Platform : MonoBehaviour
{
	public LineRenderer LineRenderer;

	void Start()
	{
		if (LineRenderer == null)
		{
			LineRenderer = GetComponentInChildren<LineRenderer>();
		}
	}

}
