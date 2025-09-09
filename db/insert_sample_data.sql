-- Update existing releases to Failed status before inserting new one
UPDATE dotlab.release SET status = 'Failed' WHERE status != 'Failed' AND status != 'Success';

-- Insert new version with incremented name
INSERT INTO dotlab.version (project_id, name, is_released)
SELECT 
    10 as project_id,
    CASE 
        WHEN name ~ '(\d+)\.(\d+)\.(\d+)$' THEN
            REGEXP_REPLACE(name, '(\d+)\.(\d+)\.(\d+)$', 
                '\1.\2.' || (CAST(REGEXP_REPLACE(name, '.*\.(\d+)$', '\1') AS INTEGER) + 1)::text)
        ELSE name || '.1'
    END as name,
    false as is_released
FROM dotlab.version 
WHERE project_id = 10 
ORDER BY id DESC 
LIMIT 1;

-- Insert Release using the newly created version
INSERT INTO dotlab.release (id, version_id, created, planned_start, deadline, current_step, status)
SELECT 
    gen_random_uuid(),
    v.id,
    NOW(),
    NOW() + INTERVAL '1 day',
    NOW() + INTERVAL '7 days',
    'Init',
    'Planned'
FROM dotlab.version v 
WHERE v.project_id = 10 
ORDER BY v.id DESC 
LIMIT 1;

-- Insert ReleaseNotificationsState for the newly created release
INSERT INTO dotlab.release_notifications_state (release_id, deadline_notification_sent)
SELECT 
    r.id,
    false
FROM dotlab.release r 
JOIN dotlab.version v ON r.version_id = v.id
WHERE v.project_id = 10 
ORDER BY r.created DESC 
LIMIT 1;