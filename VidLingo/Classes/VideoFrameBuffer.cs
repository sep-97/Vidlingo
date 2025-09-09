using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FFMpegCore;
using VidLingo.Classes;
using DrawingSize = System.Drawing.Size;

namespace VidLingo.Classes
{
    public class VideoFrameBuffer
    {
        private readonly ConcurrentQueue<(TimeSpan timestamp, string framePath)> _frameQueue;
        private readonly string _videoPath;
        private readonly DrawingSize _frameSize;
        private readonly int _maxBufferSize;
        private volatile bool _isBuffering;
        private CancellationTokenSource _bufferCts;

        public VideoFrameBuffer(string videoPath, DrawingSize frameSize, int maxBufferSize = 10)
        {
            _frameQueue = new ConcurrentQueue<(TimeSpan, string)>();
            _videoPath = videoPath;
            _frameSize = frameSize;
            _maxBufferSize = maxBufferSize;
            _bufferCts = new CancellationTokenSource();
        }

        public async Task StartBufferingAsync(TimeSpan startPosition, double frameRate = 15.0)
        {
            if (_isBuffering) return;

            _isBuffering = true;
            var frameInterval = TimeSpan.FromSeconds(1.0 / frameRate);
            var currentPosition = startPosition;

            _ = Task.Run(async () =>
            {
                try
                {
                    while (!_bufferCts.Token.IsCancellationRequested && _isBuffering)
                    {
                        if (_frameQueue.Count < _maxBufferSize)
                        {
                            await BufferFrameAsync(currentPosition);
                            currentPosition = currentPosition.Add(frameInterval);
                        }
                        else
                        {
                            await Task.Delay(100, _bufferCts.Token); // Wait if buffer is full
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    DebugHelper.LogInfo("Frame buffering cancelled");
                }
                catch (Exception ex)
                {
                    DebugHelper.LogError($"Error in frame buffering: {ex.Message}", ex);
                }
            }, _bufferCts.Token);
        }

        private async Task BufferFrameAsync(TimeSpan position)
        {
            try
            {
                var tempPath = Path.Combine(Path.GetTempPath(), $"buffer_frame_{position.Ticks}.jpg");
                await FFMpeg.SnapshotAsync(_videoPath, tempPath, _frameSize, position);
                _frameQueue.Enqueue((position, tempPath));
                DebugHelper.LogInfo($"Buffered frame at {position}");
            }
            catch (Exception ex)
            {
                DebugHelper.LogWarning($"Failed to buffer frame at {position}: {ex.Message}");
            }
        }

        public bool TryGetFrame(TimeSpan targetPosition, out string framePath)
        {
            framePath = null;

            // Look for the closest frame
            TimeSpan closestTime = TimeSpan.MaxValue;
            string closestPath = null;
            var tempQueue = new List<(TimeSpan, string)>();

            // Collect all frames to find the closest one
            while (_frameQueue.TryDequeue(out var frame))
            {
                tempQueue.Add(frame);
                var timeDiff = Math.Abs((frame.timestamp - targetPosition).TotalMilliseconds);
                if (timeDiff < Math.Abs((closestTime - targetPosition).TotalMilliseconds))
                {
                    closestTime = frame.timestamp;
                    closestPath = frame.Item2;
                }
            }

            // Re-queue frames except the one we're using
            foreach (var frame in tempQueue)
            {
                if (frame.Item2 != closestPath)
                {
                    _frameQueue.Enqueue(frame);
                }
            }

            framePath = closestPath;
            return framePath != null;
        }

        public void StopBuffering()
        {
            _isBuffering = false;
            _bufferCts?.Cancel();
            
            // Clean up buffered frames
            while (_frameQueue.TryDequeue(out var frame))
            {
                try
                {
                    if (File.Exists(frame.framePath))
                    {
                        File.Delete(frame.framePath);
                    }
                }
                catch (Exception ex)
                {
                    DebugHelper.LogWarning($"Failed to delete buffered frame: {ex.Message}");
                }
            }
        }

        public void Dispose()
        {
            StopBuffering();
            _bufferCts?.Dispose();
        }
    }
}
