-- OPTIONAL. Disposable local test database only. Creates fictional walk-in records.
USE clinic_management_db;
INSERT INTO patients(full_name,birthdate,sex,contact_no,address) VALUES
('Demo Walk-in One','1998-05-12','Female','09000000001','Fictional test address A'),
('Demo Walk-in Two','1995-08-22','Male','09000000002','Fictional test address B');
-- Create login-enabled accounts through the API, never insert plaintext passwords.
