-- Optional Supabase SQL for syncing accessibility preferences to signed-in accounts.
-- The current UI saves preferences in browser localStorage and does not require this table.
-- Run in Supabase SQL Editor only if you later add authenticated Supabase syncing.

CREATE TABLE IF NOT EXISTS public.accessibility_preferences (
    user_id UUID PRIMARY KEY REFERENCES auth.users(id) ON DELETE CASCADE,
    text_size TEXT NOT NULL DEFAULT 'normal'
        CHECK (text_size IN ('normal', 'large', 'larger')),
    high_contrast BOOLEAN NOT NULL DEFAULT FALSE,
    dyslexia_font BOOLEAN NOT NULL DEFAULT FALSE,
    reduce_motion BOOLEAN NOT NULL DEFAULT FALSE,
    light_theme BOOLEAN NOT NULL DEFAULT FALSE,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE public.accessibility_preferences ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "Users can read own accessibility preferences"
    ON public.accessibility_preferences;
CREATE POLICY "Users can read own accessibility preferences"
    ON public.accessibility_preferences FOR SELECT TO authenticated
    USING (auth.uid() = user_id);

DROP POLICY IF EXISTS "Users can insert own accessibility preferences"
    ON public.accessibility_preferences;
CREATE POLICY "Users can insert own accessibility preferences"
    ON public.accessibility_preferences FOR INSERT TO authenticated
    WITH CHECK (auth.uid() = user_id);

DROP POLICY IF EXISTS "Users can update own accessibility preferences"
    ON public.accessibility_preferences;
CREATE POLICY "Users can update own accessibility preferences"
    ON public.accessibility_preferences FOR UPDATE TO authenticated
    USING (auth.uid() = user_id)
    WITH CHECK (auth.uid() = user_id);
