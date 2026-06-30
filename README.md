# Logiciel d'Acquisition et de Traitement d'Image (WPF / OpenCV)

Application industrielle de capture vidéo et de traitement d'image en temps réel, développée dans le cadre d'un test technique.

## 🚀 Fonctionnalités
- **Capture Live :** Contrôle du flux de la webcam (Démarrer / Arrêter).
- **Affichage Side-by-Side :** Visualisation simultanée du flux brut en direct et du flux traité.
- **Traitement Industriel :** Pipeline algorithmique à la demande (Conversion Niveaux de Gris + Seuillage d'Otsu) simulant une détection de défauts de surface.

## 🛠️ Stack Technique & Choix d'Architecture
- **Framework :** .NET / WPF (Windows Presentation Foundation)
- **Pattern :** MVVM Strict (Model-View-ViewModel) pour un découplage total UI/Métier et une testabilité accrue.
- **Vision par Ordinateur :** `OpenCvSharp4` (+ runtime Windows), le standard de référence en vision industrielle.
- **Gestion des Threads :** Utilisation optimisée de la méthode `.Freeze()` sur les objets `BitmapSource` pour garantir l'immuabilité inter-thread et la fluidité de l'IHM.

## 📂 Structure du Projet
- `Views/` : Interfaces graphiques (XAML uniquement, aucun code-behind métier).
- `ViewModels/` : Logique de présentation et gestion des états observables.
- `Services/` : Isolation de la capture matérielle (`CameraService`) et des algorithmes de vision (`ImageProcessingService`).
- `Outils/` : Implémentation native et légère du pattern `RelayCommand` sans framework tiers.
