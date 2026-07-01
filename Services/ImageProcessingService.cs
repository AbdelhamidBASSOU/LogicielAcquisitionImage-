using OpenCvSharp;
using System;

namespace LogicielAcquisitionImage.Services
{
    public class ImageProcessingService : IImageProcessingService
    {
        public Mat ApplyIndustrialThreshold(Mat inputFrame)
        {
            if (inputFrame == null)
            {
                throw new ArgumentNullException(nameof(inputFrame));
            }

            if (inputFrame.Empty())
            {
                throw new ArgumentException("Le frame d'entrée est vide.", nameof(inputFrame));
            }

            Mat grayMat = new Mat();
            try
            {
                // Conversion en niveaux de gris
                Cv2.CvtColor(inputFrame, grayMat, ColorConversionCodes.BGR2GRAY);

                Mat thresholdMat = new Mat();
                try
                {
                    // Seuillage binaire industriel (Otsu + Binary)
                    Cv2.Threshold(grayMat, thresholdMat, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
                    return thresholdMat;
                }
                catch
                {
                    thresholdMat.Dispose();
                    throw;
                }
            }
            finally
            {
                grayMat.Dispose();
            }
        }
    }
}
