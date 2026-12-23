-- 01_schema.sql ve 02_seed.sql'den SONRA, yönetici (postgres) rolüyle bir kez çalıştırın.
-- Salon / eğitmen / ders türü ekleme-silme ve üye / oturum silme için backend rolüne gereken yetkileri verir.
-- Mevcut tabloları ve verileri değiştirmez; tekrar çalıştırılması zararsızdır.
BEGIN;
GRANT INSERT, DELETE ON studio.rooms, studio.trainers, studio.lesson_types TO studio_backend;
GRANT DELETE ON studio.sessions, studio.members, studio.membership_dues TO studio_backend;
GRANT USAGE, SELECT ON SEQUENCE studio.rooms_id_seq, studio.trainers_id_seq, studio.lesson_types_id_seq TO studio_backend;
COMMIT;
