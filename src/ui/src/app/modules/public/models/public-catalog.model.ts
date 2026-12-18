export interface PublicSocialProfile {
  platform: string;
  url: string;
}

export interface PublicListSummary {
  id: string;
  name: string;
  description: string;
  entityType?: string | null;
  entityTypes?: string[];
}

export interface PublicProfile {
  username: string;
  displayName: string;
  bio: string;
  image: string;
  socialProfiles: PublicSocialProfile[];
  lists: PublicListSummary[];
}

export interface PublicExternalLink {
  url: string;
  title?: string | null;
  platform?: string | null;
}

export interface PublicAttribute {
  key: string;
  name: string;
  type: string;
}

export interface PublicEntry {
  id: string;
  entityId: string;
  entityType?: string | null;
  identifierType?: string | null;
  identifierValue?: string | null;
  name: string;
  imageUrl?: string | null;
  link?: string | null;
  author?: string | null;
  director?: string | null;
  actors?: string | null;
  genre?: string | null;
  themes?: string | null;
  attributes: Record<string, unknown>;
  order: number;
}

export interface PublicList {
  id: string;
  name: string;
  description: string;
  entityType?: string | null;
  entityTypes?: string[];
  ownerUsername: string;
  ownerDisplayName: string;
  ownerProfilePublic: boolean;
  referralLink?: string | null;
  externalLinks: PublicExternalLink[];
  attributes: PublicAttribute[];
  entries: PublicEntry[];
}
