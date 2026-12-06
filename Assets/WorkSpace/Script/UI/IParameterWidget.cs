/// <summary>
/// 各パラメータ型のUIウィジェットが実装する共通インターフェース。
/// ParameterUIControllerはこれ経由でウィジェットを一律に扱い、
/// 型ごとの具体的な実装(Slider, ColorPicker, Toggleなど)を知らずに済む。
/// </summary>
public interface IParameterWidget
{
    void Bind(ShaderObject target, ShaderParameter param);
}
