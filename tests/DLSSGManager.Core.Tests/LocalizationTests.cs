namespace DLSSGManager.Tests;

public class LocalizationTests
{
    [Fact]
    public void Chinese_and_English_have_the_same_translation_keys()
    {
        var chinese = Strings.For(Languages.ChineseSimplified);
        var english = Strings.For(Languages.English);

        Assert.Equal(chinese.Keys.Order(StringComparer.Ordinal), english.Keys.Order(StringComparer.Ordinal));
    }
}
