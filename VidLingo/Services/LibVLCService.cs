using LibVLCSharp.Shared;
using System;
using VidLingo.Classes;

namespace VidLingo.Services
{
    public interface ILibVLCService
    {
        bool IsInitialized { get; }
        LibVLC GetLibVLC();
        void Initialize();
    }

    public class LibVLCService : ILibVLCService
    {
        private LibVLC? _libVLC;
        private static bool _isInitialized = false;

        public bool IsInitialized => _isInitialized;

        public void Initialize()
        {
            if (_isInitialized) return;

            try
            {
                Core.Initialize();
                _libVLC = new LibVLC();
                _isInitialized = true;
                DebugHelper.LogVideoInfo("LibVLC initialized successfully");
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Failed to initialize LibVLC: {ex.Message}", ex);
                throw;
            }
        }

        public LibVLC GetLibVLC()
        {
            if (!_isInitialized || _libVLC == null)
            {
                Initialize();
            }
            return _libVLC!;
        }

        public void Dispose()
        {
            _libVLC?.Dispose();
            _libVLC = null;
            _isInitialized = false;
        }
    }
}
