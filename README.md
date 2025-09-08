# AUTH SYSTEM

A .NET 8 authentication API with Redis and MailKit for OTP-based email verification and password reset.

## Setup Instructions
1. Clone repo: `git clone https://github.com/Habeeb958/AuthSystem`
2. Run Redis: `docker run -d -p 6379:6379 redis`
3. Set environment variables (see below).
4. Run app: `dotnet run`

## Environment Variables
- `EmailSettings__SmtpServer` = smtp.gmail.com  
- `EmailSettings__Port` = 587  
- `EmailSettings__SenderEmail` = your_email@gmail.com  
- `EmailSettings__SenderName` = AuthSystem  
- `EmailSettings__Password` = your_app_password  
- `Redis__ConnectionString` = localhost:6379  

## API Documentation
Swagger available at: `https://localhost:5001/swagger`

## GitHub Repository
https://github.com/Habeeb958/AuthSystem

## Deployment Link
Live API: `https://authsystem-97jh.onrender.com/swagger/index.html`
