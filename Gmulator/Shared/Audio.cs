namespace Gmulator.Shared;

public class Audio
{
    public static AudioStream Stream { get; private set; }
    private static int _chunkFrames;
    private static float[] _ringBuffer = [];
    private static float[] _transferBuffer = [];
    private static int _readPos;
    private static int _writePos;
    private static int _count;
    private static float _lastLeft;
    private static float _lastRight;

    public Audio()
    {
        Raylib.InitAudioDevice();
    }

    public static void Init(uint frequency, int frames, uint samplesize = 32)
    {
        _chunkFrames = frames;
        _ringBuffer = new float[frames * 2 * 8];
        _transferBuffer = new float[frames * 2];
        _readPos = _writePos = _count = 0;

        Raylib.SetAudioStreamBufferSizeDefault(_chunkFrames);
        Stream = Raylib.LoadAudioStream(frequency, samplesize, 2);
        Raylib.PlayAudioStream(Stream);
    }

    public static void SetVolume(int value)
    {
        float volume = value / 100f;
        Raylib.SetMasterVolume(volume);
        Raylib.SetAudioStreamVolume(Stream, volume);
    }

    public unsafe static void Update(ReadOnlySpan<float> samples, bool fastforward = false)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            if (_count == _ringBuffer.Length)
            {
                if (fastforward) break;
                _readPos = (_readPos + 1) % _ringBuffer.Length;
                _count--;
            }

            _ringBuffer[_writePos] = samples[i];
            _writePos = (_writePos + 1) % _ringBuffer.Length;
            _count++;
        }

        int neededElements = _chunkFrames * 2;
        if (Raylib.IsAudioStreamProcessed(Stream))
        {
            if (_count>=neededElements)
            {
                for (int i = 0; i < neededElements; i++)
                {
                    _transferBuffer[i] = _ringBuffer[_readPos];
                    _readPos = (_readPos + 1) % _ringBuffer.Length;
                    _count--;
                }
                _lastLeft = _transferBuffer[neededElements - 2];
                _lastRight = _transferBuffer[neededElements - 1];
            }
            else
            {
                for (int i = 0; i < neededElements; i += 2)
                {
                    _transferBuffer[i] = _lastLeft;
                    _transferBuffer[i + 1] = _lastRight;
                }
            }

            fixed (void* ptr = _transferBuffer)
                Raylib.UpdateAudioStream(Stream, ptr, _chunkFrames);
        }
    }

    public static void Unload()
    {
        Raylib.UnloadAudioStream(Stream);
        Raylib.CloseAudioDevice();
    }
}
