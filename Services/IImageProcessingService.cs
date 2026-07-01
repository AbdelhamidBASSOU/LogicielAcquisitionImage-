using OpenCvSharp;

namespace LogicielAcquisitionImage.Services
{
    public interface IImageProcessingService
    {
        Mat ApplyIndustrialThreshold(Mat inputFrame);
    }
}
