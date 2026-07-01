using OpenCvSharp;
using System;
using System.Windows.Threading;

namespace LogicielAcquisitionImage.Services
{
    public class CameraService : ICameraService, IDisposable
    {
        private VideoCapture? _videoCapture;
        private DispatcherTimer? _timer;
        private bool _isCapturing;

        public bool IsCapturing
        {
            get => _isCapturing;
            private set => _isCapturing = value;
        }

        public event Action<Mat>? OnFrameCaptured;
        public event Action<string>? OnErrorOccurred;

        public void StartCapture()
        {
            if (IsCapturing) return;

            try
            {
                // Tenter d'ouvrir la caméra par défaut (index 0)
                _videoCapture = new VideoCapture(0);
                
                if (!_videoCapture.IsOpened())
                {
                    _videoCapture.Dispose();
                    _videoCapture = null;
                    OnErrorOccurred?.Invoke("Impossible d'ouvrir la caméra (Index 0).");
                    return;
                }

                IsCapturing = true;

                // Configuration du DispatcherTimer (~30ms, soit environ 30 FPS)
                // pour s'assurer que les événements s'exécutent sur le thread UI
                _timer = new DispatcherTimer(DispatcherPriority.Render);
                _timer.Interval = TimeSpan.FromMilliseconds(33);
                _timer.Tick += Timer_Tick;
                _timer.Start();
            }
            catch (Exception ex)
            {
                StopCapture();
                OnErrorOccurred?.Invoke($"Erreur lors de l'initialisation de la caméra : {ex.Message}");
            }
        }

        public void StopCapture()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Tick -= Timer_Tick;
                _timer = null;
            }

            if (_videoCapture != null)
            {
                if (_videoCapture.IsOpened())
                {
                    _videoCapture.Release();
                }
                _videoCapture.Dispose();
                _videoCapture = null;
            }

            IsCapturing = false;
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (_videoCapture == null || !_videoCapture.IsOpened())
            {
                return;
            }

            Mat frame = new Mat();
            try
            {
                // Lecture de la frame courante
                if (_videoCapture.Read(frame) && !frame.Empty())
                {
                    OnFrameCaptured?.Invoke(frame);
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred?.Invoke($"Erreur lors de la capture de l'image : {ex.Message}");
                StopCapture();
            }
            finally
            {
                // Nettoyage impératif de la mémoire non managée
                frame.Dispose();
            }
        }

        public void Dispose()
        {
            StopCapture();
            GC.SuppressFinalize(this);
        }

        ~CameraService()
        {
            // Libération des ressources de capture non managées lors de la destruction
            if (_videoCapture != null)
            {
                _videoCapture.Dispose();
            }
        }
    }
}
