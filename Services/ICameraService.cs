using OpenCvSharp;
using System;

namespace LogicielAcquisitionImage.Services
{
    public interface ICameraService
    {
        void StartCapture();
        void StopCapture();
        bool IsCapturing { get; }
        event Action<Mat> OnFrameCaptured;
        event Action<string> OnErrorOccurred;
    }
}
