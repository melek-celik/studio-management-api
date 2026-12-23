namespace StudioManagement.Services;

// Kayıt başka kayıtlar tarafından kullanıldığı veya aynı isim zaten var olduğu için işlem yapılamaz (HTTP 409).
public class ConflictException(string message) : Exception(message);
