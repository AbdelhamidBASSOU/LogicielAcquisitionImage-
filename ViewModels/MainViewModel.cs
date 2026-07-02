using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using LogicielAcquisitionImage.Outils;
using LogicielAcquisitionImage.Services;

namespace LogicielAcquisitionImage.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly ICameraService _cameraService;
        private readonly IImageProcessingService _imageProcessingService;

        private BitmapSource? _rawFrame;
        private BitmapSource? _processedFrame;
        private string _statusMessage = "Prêt.";
        
        private readonly object _frameLock = new object();
        private Mat? _latestRawFrame;

        public MainViewModel()
        {
            _cameraService = new CameraService();
            _imageProcessingService = new ImageProcessingService();

            StartCommand = new RelayCommand(_ => ToggleCamera());
            ApplyFilterCommand = new RelayCommand(_ => ApplyFilter(), _ => CanApplyFilter());
            SaveImageCommand = new RelayCommand(_ => SaveCapture(), _ => CanSaveCapture());

            _cameraService.OnFrameCaptured += CameraService_OnFrameCaptured;
            _cameraService.OnErrorOccurred += CameraService_OnErrorOccurred;
        }

        public ICommand StartCommand { get; }
        public ICommand ApplyFilterCommand { get; }
        public ICommand SaveImageCommand { get; }

        public BitmapSource? RawFrame
        {
            get => _rawFrame;
            set
            {
                if (_rawFrame != value)
                {
                    _rawFrame = value;
                    OnPropertyChanged();
                    // Force l'interface utilisateur à réévaluer l'état des commandes (comme ApplyFilterCommand)
                    System.Windows.Input.CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public BitmapSource? ProcessedFrame
        {
            get => _processedFrame;
            set
            {
                if (_processedFrame != value)
                {
                    _processedFrame = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsCameraRunning => _cameraService.IsCapturing;

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (_statusMessage != value)
                {
                    _statusMessage = value;
                    OnPropertyChanged();
                }
            }
        }

        private void SaveCapture()
        {
            Mat? rawClone = null;
            lock (_frameLock)
            {
                if (_latestRawFrame != null && !_latestRawFrame.IsDisposed && !_latestRawFrame.Empty())
                {
                    rawClone = _latestRawFrame.Clone();
                }
            }

            if (rawClone == null)
            {
                StatusMessage = "Aucune image disponible pour la sauvegarde.";
                return;
            }

            try
            {
                string directoryPath = @"C:\Users\Lazarus\Downloads\source\images";
                if (!System.IO.Directory.Exists(directoryPath))
                {
                    System.IO.Directory.CreateDirectory(directoryPath);
                }

                string fileName = $"capture_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                string filePath = System.IO.Path.Combine(directoryPath, fileName);

                // Sauvegarder l'image brute sur le disque via OpenCV
                Cv2.ImWrite(filePath, rawClone);

                StatusMessage = $"Image sauvegardée : {fileName}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Erreur lors de la sauvegarde : {ex.Message}";
            }
            finally
            {
                rawClone?.Dispose();
            }
        }

        private bool CanSaveCapture()
        {
            return RawFrame != null;
        }

        private void ToggleCamera()
        {
            try
            {
                if (_cameraService.IsCapturing)
                {
                    _cameraService.StopCapture();
                    StatusMessage = "Caméra arrêtée.";
                    ClearFrames();
                }
                else
                {
                    _cameraService.StartCapture();
                    if (_cameraService.IsCapturing)
                    {
                        StatusMessage = "Caméra démarrée.";
                    }
                }
                OnPropertyChanged(nameof(IsCameraRunning));
            }
            catch (Exception ex)
            {
                StatusMessage = $"Erreur d'action caméra : {ex.Message}";
            }
        }

        private void ApplyFilter()
        {
            Mat? rawClone = null;
            lock (_frameLock)
            {
                if (_latestRawFrame != null && !_latestRawFrame.IsDisposed && !_latestRawFrame.Empty())
                {
                    rawClone = _latestRawFrame.Clone();
                }
            }

            if (rawClone == null)
            {
                StatusMessage = "Aucune image brute disponible pour le traitement.";
                return;
            }

            try
            {
                // Appliquer le traitement
                using (Mat processedMat = _imageProcessingService.ApplyIndustrialThreshold(rawClone))
                {
                    if (processedMat != null && !processedMat.Empty())
                    {
                        // Conversion en BitmapSource pour l'affichage WPF
                        var bitmap = processedMat.ToWriteableBitmap();
                        bitmap.Freeze(); // Assurer l'immuabilité inter-thread
                        
                        ProcessedFrame = bitmap;
                        StatusMessage = "Seuillage industriel appliqué avec succès.";
                    }
                    else
                    {
                        StatusMessage = "Le filtre a généré une image vide.";
                    }
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Erreur de traitement d'image : {ex.Message}";
            }
            finally
            {
                rawClone.Dispose();
            }
        }

        private bool CanApplyFilter()
        {
            return IsCameraRunning && RawFrame != null;
        }

        private void CameraService_OnFrameCaptured(Mat mat)
        {
            try
            {
                // Conversion directe de la Mat OpenCV en WriteableBitmap (BitmapSource)
                var bitmap = mat.ToWriteableBitmap();
                bitmap.Freeze(); // Essentiel pour la sécurité inter-thread en WPF

                // Mise à jour de l'image brute affichée
                RawFrame = bitmap;

                // Mise à jour de la copie interne de la frame brute
                lock (_frameLock)
                {
                    _latestRawFrame?.Dispose();
                    _latestRawFrame = mat.Clone();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur conversion frame : {ex.Message}");
            }
        }

        private void CameraService_OnErrorOccurred(string error)
        {
            // S'assurer que le message est mis à jour sur le thread principal
            if (Application.Current != null)
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    StatusMessage = $"Erreur caméra : {error}";
                    OnPropertyChanged(nameof(IsCameraRunning));
                    ClearFrames();
                }));
            }
            else
            {
                StatusMessage = $"Erreur caméra : {error}";
                OnPropertyChanged(nameof(IsCameraRunning));
                ClearFrames();
            }
        }

        private void ClearFrames()
        {
            lock (_frameLock)
            {
                _latestRawFrame?.Dispose();
                _latestRawFrame = null;
            }
            RawFrame = null;
            ProcessedFrame = null;
        }

        public void Dispose()
        {
            _cameraService.OnFrameCaptured -= CameraService_OnFrameCaptured;
            _cameraService.OnErrorOccurred -= CameraService_OnErrorOccurred;

            if (_cameraService is IDisposable disposableCamera)
            {
                disposableCamera.Dispose();
            }

            ClearFrames();
            GC.SuppressFinalize(this);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
