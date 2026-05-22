using UnityEngine;
using UnityEngine.Audio;

public class AudioPool : MonoBehaviour
{
	[SerializeField] private AudioSource _prefab;
	[SerializeField] private int _poolSize = 5;

	private AudioSource[] _sources;
	private int _index;

	void Awake()
	{
		_sources = new AudioSource[_poolSize];

		for (int i = 0; i < _poolSize; i++)
		{
			_sources[i] = Instantiate(_prefab, transform);
		}
	}

	public void Play(AudioResource resource, float volume = 1f)
	{
		AudioSource source = _sources[_index];

		source.volume = volume;
		source.resource = resource;
		source.Play();

		_index = (_index + 1) % _poolSize;
	}
}
