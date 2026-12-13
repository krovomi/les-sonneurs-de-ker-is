using Foundation;

namespace KerIs.App;

// Depuis le SDK iOS 27 (Xcode 27), une appli qui n'adopte pas le cycle de vie par « scènes » s'arrête au lancement.
// Le délégué de scène de MAUI suffit ; il est déclaré dans Info.plist (UIApplicationSceneManifest).
[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
