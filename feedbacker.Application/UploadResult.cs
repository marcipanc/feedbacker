namespace feedbacker.Application;
// Нужно для процесса передачи файлав от фронта на бэк, пока так, дальше можно переделать под нужды (D2Roman)
public sealed record UploadResult(string FileName, long SizeBytes, string Message);
