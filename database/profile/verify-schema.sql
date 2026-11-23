-- Isolated metadata/constraint check. All fixture writes are rolled back.
BEGIN;
DO $$
DECLARE u uuid := '00000000-0000-4000-8000-000000000004';
BEGIN
 IF EXISTS (SELECT 1 FROM profile.profiles WHERE user_id=u) THEN RAISE EXCEPTION 'Fixture ID already in use'; END IF;
 INSERT INTO profile.profiles(user_id,picture_object_key,content_type,size_bytes) VALUES(u,'fixture/first.png','image/png',1);
 UPDATE profile.profiles SET picture_object_key='fixture/second.jpg',content_type='image/jpeg',size_bytes=2097152 WHERE user_id=u;
 IF NOT EXISTS(SELECT 1 FROM profile.profiles WHERE user_id=u AND size_bytes=2097152 AND picture_object_key='fixture/second.jpg') THEN RAISE EXCEPTION 'Round trip failed'; END IF;
 BEGIN UPDATE profile.profiles SET size_bytes=2097153 WHERE user_id=u; RAISE EXCEPTION 'Oversize accepted'; EXCEPTION WHEN check_violation THEN NULL; END;
 BEGIN UPDATE profile.profiles SET size_bytes=0 WHERE user_id=u; RAISE EXCEPTION 'Empty accepted'; EXCEPTION WHEN check_violation THEN NULL; END;
 BEGIN UPDATE profile.profiles SET content_type='image/svg+xml' WHERE user_id=u; RAISE EXCEPTION 'SVG accepted'; EXCEPTION WHEN check_violation THEN NULL; END;
 BEGIN UPDATE profile.profiles SET content_type=NULL WHERE user_id=u; RAISE EXCEPTION 'Partial fields accepted'; EXCEPTION WHEN check_violation THEN NULL; END;
 IF NOT EXISTS(SELECT 1 FROM profile.profiles WHERE user_id=u AND size_bytes=2097152 AND content_type='image/jpeg') THEN RAISE EXCEPTION 'Rejected update changed row'; END IF;
END $$;
ROLLBACK;
SELECT 'roundtrip_and_constraints_passed_rolled_back' AS result;
