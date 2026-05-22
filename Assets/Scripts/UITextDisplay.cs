using TMPro;
using UnityEngine;

public class UITextDisplay : MonoBehaviour
{
	// Public
	public TextMeshProUGUI MainText;
	public float CharactersPerSecond = 25;
	public float WaitAfterSeconds = 3;

	// Private
	private string _currentText;
	private char[] _wholeTextArray;
	private float _timeElapsed;
	private float _wholeTextTime;
	private float _charProgress;
	private int _arrayIndex;
	private Vector3 _displayPosition;

	void Start()
	{
		Hide();
	}

	void Update()
	{
		UpdatePosition();
		_timeElapsed += Time.deltaTime;
		_charProgress += Time.deltaTime * CharactersPerSecond;
		if (_timeElapsed > _wholeTextTime + WaitAfterSeconds)
		{
			Hide();
			return;
		}
		else if (_arrayIndex < _wholeTextArray.Length)
		{
			while (_charProgress > 1 && _arrayIndex < _wholeTextArray.Length)
			{
				_charProgress -= 1;
				_currentText += _wholeTextArray[_arrayIndex];
				_arrayIndex++;
			}
		}
		MainText.text = _currentText;
	}

	public void DisplayText(string text, Vector3 position)
	{
		gameObject.SetActive(true);
		_wholeTextArray = text.ToCharArray();
		_wholeTextTime = text.Length / CharactersPerSecond;
		_timeElapsed = 0;
		_currentText = "";
		MainText.text = _currentText;
		_arrayIndex = 0;
		_charProgress = 0;
		_displayPosition = position;
		UpdatePosition();
	}
	void UpdatePosition()
	{
		Vector2 screenPos = Camera.main.WorldToScreenPoint(_displayPosition);
		screenPos.y += 200;
		transform.position = screenPos;
	}
	public void Hide()
	{
		gameObject.SetActive(false);
	}
}
