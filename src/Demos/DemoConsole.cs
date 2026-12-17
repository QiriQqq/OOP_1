static class DemoConsole
{
    public static void TryAndReport(Action action, string description)
    {
        try
        {
            action();
            Console.WriteLine($"Ошибка: {description} не была отклонена");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ожидаемое отклонение ({description}): {ex.Message}");
        }
    }
}
