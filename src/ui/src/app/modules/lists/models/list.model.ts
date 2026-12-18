export type ListShareRole = 'owner' | 'editor' | 'adder' | 'viewer' | string;

export type ListMemberRole = 'editor' | 'adder' | 'viewer';

export const LIST_MEMBER_ROLE_OPTIONS: { value: ListMemberRole; label: string; description: string }[] = [
  { value: 'editor', label: 'Editor', description: 'Can add and edit items' },
  { value: 'adder', label: 'Add only', description: 'Can add items, not edit existing ones' },
  { value: 'viewer', label: 'Viewer', description: 'Read only' },
];

export interface ListShareMember {
  userId: string;
  username: string;
  displayName: string;
  role: ListShareRole;
  shareLabel?: string | null;
  added: string;
}

export interface ShareListRequest {
  usernames?: string[];
  shareGroupId?: string;
  role?: ListMemberRole | string;
  shareLabel?: string;
}

export interface UpdateListShareRoleRequest {
  role: ListMemberRole | string;
}

export interface ShareGroupMember {
  userId: string;
  username: string;
  displayName: string;
}

export interface ShareGroup {
  id: string;
  name: string;
  members: ShareGroupMember[];
  added: string;
  edited: string | null;
}

export interface CreateShareGroupRequest {
  name: string;
  usernames?: string[];
}

export interface ListSummary {
  id: string;
  name: string;
  description: string;
  visibility: 'private' | 'public' | string;
  entityType?: string | null;
  entityTypes?: string[];
  referralLink?: string | null;
  myRole?: ListShareRole;
  isOwned?: boolean;
  isCopy?: boolean;
  shareLabel?: string | null;
  added: string;
  edited: string | null;
}

export interface ListViewSettings {
  sortBy: string;
  sortDirection: 'ascending' | 'descending' | string;
  viewMode: 'list' | 'grid' | string;
  visibleFields?: string[];
  publicFields?: string[];
}

export type ListAttributeType = 'text' | 'number' | 'boolean' | 'url' | 'list';

export interface ExternalLink {
  url: string;
  title?: string | null;
  platform?: string | null;
}

export interface ListAttributeDefinition {
  key: string;
  name: string;
  description?: string | null;
  type: ListAttributeType | string;
  isPublic?: boolean;
  scope?: string;
}

export interface ListDetail {
  id: string;
  ownerId: string;
  name: string;
  description: string;
  visibility: 'private' | 'public' | string;
  entityType?: string | null;
  entityTypes?: string[];
  referralLink?: string | null;
  externalLinks?: ExternalLink[];
  attributes?: ListAttributeDefinition[];
  viewSettings: ListViewSettings;
  myRole?: ListShareRole;
  isOwned?: boolean;
  isCopy?: boolean;
  shareLabel?: string | null;
  members?: ListShareMember[];
  added: string;
  edited: string | null;
}

export interface CopyPublicListRequest {
  username: string;
  listId: string;
}

export interface CreateListRequest {
  name: string;
  description?: string;
  entityType?: string;
  entityTypes?: string[];
  visibility?: string;
  referralLink?: string;
}

export interface UpdateListRequest {
  name?: string;
  description?: string;
  entityType?: string;
  entityTypes?: string[];
  visibility?: string;
  referralLink?: string;
  externalLinks?: Array<{
    url: string;
    title?: string;
    platform?: string;
  }>;
  attributes?: Array<{
    key?: string;
    name: string;
    description?: string;
    type: ListAttributeType | string;
    isPublic?: boolean;
  }>;
}

export const LIST_ATTRIBUTE_TYPE_OPTIONS: Array<{ value: ListAttributeType; label: string }> = [
  { value: 'text', label: 'Text' },
  { value: 'number', label: 'Number' },
  { value: 'boolean', label: 'True / false' },
  { value: 'url', label: 'URL' },
  { value: 'list', label: 'List (comma-separated)' },
];

export interface UpdateListViewSettingsRequest {
  sortBy?: string;
  sortDirection?: string;
  viewMode?: string;
  visibleFields?: string[];
  publicFields?: string[];
}

export type ListFieldKey =
  | 'name'
  | 'author'
  | 'director'
  | 'actors'
  | 'genre'
  | 'themes'
  | 'link'
  | 'read'
  | 'visited'
  | 'seen'
  | 'added'
  | 'addedBy';

export interface ListInvite {
  id: string;
  listId: string;
  listName: string;
  code: string;
  role: ListShareRole;
  added: string;
  isUsed: boolean;
  usedAt?: string | null;
  usedByUserId?: string | null;
  usedByUsername?: string | null;
  usedByDisplayName?: string | null;
}

export interface CreateListInviteRequest {
  role?: ListMemberRole | string;
}

export interface RedeemListInviteRequest {
  code: string;
}

export interface RedeemListInviteResponse {
  listId: string;
  listName: string;
  role: ListShareRole;
}

export interface ListFieldOption {
  key: ListFieldKey;
  label: string;
}

export const PUBLIC_ENTRY_FIELD_OPTIONS: ListFieldOption[] = [
  { key: 'author', label: 'Author' },
  { key: 'director', label: 'Director' },
  { key: 'actors', label: 'Actors' },
  { key: 'genre', label: 'Genre' },
  { key: 'themes', label: 'Themes' },
  { key: 'link', label: 'Link' },
];

export const LIST_FIELD_OPTIONS: ListFieldOption[] = [
  { key: 'name', label: 'Name' },
  { key: 'author', label: 'Author' },
  { key: 'director', label: 'Director' },
  { key: 'actors', label: 'Actors' },
  { key: 'genre', label: 'Genre' },
  { key: 'themes', label: 'Themes' },
  { key: 'link', label: 'Link' },
  { key: 'read', label: 'Read' },
  { key: 'visited', label: 'Visited' },
  { key: 'seen', label: 'Seen' },
  { key: 'added', label: 'Date added' },
  { key: 'addedBy', label: 'Added by' },
];

export type EntityTypeInput = string | readonly (string | null | undefined)[] | null | undefined;

export function normaliseEntityTypes(entityType: EntityTypeInput): string[] {
  const values = Array.isArray(entityType) ? entityType : [entityType];
  const seen = new Set<string>();
  const result: string[] = [];
  for (const value of values) {
    const type = (value || '').trim().toLowerCase();
    if (!type || seen.has(type)) {
      continue;
    }

    seen.add(type);
    result.push(type);
  }

  return result;
}

export function acceptedEntityTypes(
  list: { entityType?: string | null; entityTypes?: readonly string[] | null } | null | undefined,
): string[] {
  const configured = normaliseEntityTypes(list?.entityTypes);
  if (configured.length > 0) {
    return configured;
  }

  return normaliseEntityTypes(list?.entityType);
}

export function entityTypeLabel(entityType: string | null | undefined): string {
  const type = (entityType || '').trim().toLowerCase();
  switch (type) {
    case 'film':
      return 'Film';
    case 'tv':
      return 'TV';
    case 'book':
      return 'Book';
    case 'recipe':
      return 'Recipe';
    case 'country':
      return 'Country';
    default:
      if (!type) {
        return '';
      }

      return type
        .replace(/[-_]+/g, ' ')
        .replace(/\b\w/g, (character) => character.toUpperCase());
  }
}

export function entityTypesLabel(entityTypes: EntityTypeInput): string {
  return normaliseEntityTypes(entityTypes)
    .map((type) => entityTypeLabel(type))
    .filter(Boolean)
    .join(', ');
}

export function defaultVisibleFields(entityType: EntityTypeInput): ListFieldKey[] {
  const types = normaliseEntityTypes(entityType);
  if (types.length === 0) {
    return ['name', 'link'];
  }

  const keys = new Set<ListFieldKey>(['name']);
  for (const type of types) {
    switch (type) {
      case 'book':
        keys.add('author');
        keys.add('genre');
        keys.add('read');
        break;
      case 'film':
      case 'tv':
        keys.add('director');
        keys.add('genre');
        keys.add('seen');
        break;
      case 'country':
        keys.add('visited');
        break;
      default:
        keys.add('link');
        break;
    }
  }

  return LIST_FIELD_OPTIONS.map((option) => option.key).filter((key) => keys.has(key));
}

export function availableFieldsForEntityType(entityType: EntityTypeInput): ListFieldOption[] {
  const types = normaliseEntityTypes(entityType);
  const keys = new Set<ListFieldKey>(['name', 'link', 'added', 'addedBy']);

  for (const type of types) {
    if (type === 'book') {
      keys.add('author');
      keys.add('genre');
      keys.add('themes');
      keys.add('read');
    }
    if (type === 'film' || type === 'tv') {
      keys.add('director');
      keys.add('actors');
      keys.add('genre');
      keys.add('seen');
    }
    if (type === 'country') {
      keys.add('visited');
    }
  }

  return LIST_FIELD_OPTIONS.filter((option) => keys.has(option.key));
}
