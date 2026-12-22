-- ============================================================================
-- CyberPortal Incremental Migration 003: Owner Contact Requests + RLS
-- Run in Supabase -> SQL Editor (Database) -> Run
-- ============================================================================

CREATE TABLE IF NOT EXISTS public.owner_contact_requests (
    id              UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    requester_id    UUID         NOT NULL REFERENCES public.users(id) ON DELETE CASCADE,
    reason          VARCHAR(500) NOT NULL,
    status          VARCHAR(20)  NOT NULL DEFAULT 'Pending',
    reviewed_by_id  UUID         REFERENCES public.users(id) ON DELETE SET NULL,
    reviewed_at     TIMESTAMPTZ,
    conversation_id UUID         REFERENCES public.conversations(id) ON DELETE SET NULL,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_owner_req_status CHECK (status IN ('Pending', 'Approved', 'Rejected'))
);

CREATE INDEX IF NOT EXISTS ix_owner_req_requester_status
    ON public.owner_contact_requests (requester_id, status);

CREATE INDEX IF NOT EXISTS ix_owner_req_status_created
    ON public.owner_contact_requests (status, created_at DESC);

-- Security Hardening: enable RLS and revoke Data API access (backend-only)
ALTER TABLE public.owner_contact_requests ENABLE ROW LEVEL SECURITY;
REVOKE ALL ON TABLE public.owner_contact_requests FROM anon, authenticated;

SELECT 'owner_contact_requests ready' AS status,
       (SELECT rowsecurity FROM pg_tables WHERE schemaname = 'public' AND tablename = 'owner_contact_requests') AS rls_enabled;
