export type UserRole = 'Requester' | 'Administrator';
export type RequestStatus = 'Submitted' | 'Accepted' | 'Rejected';
export type RequestSortField = 'Submitted' | 'Start' | 'Requester' | 'Status';

export interface UserProfile {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
}

export interface Building {
  id: number;
  name: string;
}

export interface Site {
  id: number;
  name: string;
  buildings: Building[];
}

export interface Region {
  id: number;
  name: string;
  sites: Site[];
}

export interface LocationSummary {
  regionId: number;
  regionName: string;
  siteId: number;
  siteName: string;
  buildingId: number;
  buildingName: string;
}

export interface RequestSummary {
  id: number;
  reference: string;
  requesterName: string;
  requesterEmail: string;
  costCode: string;
  location: LocationSummary;
  startUtc: string;
  endUtc: string;
  status: RequestStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface StatusChange {
  fromStatus: RequestStatus | null;
  toStatus: RequestStatus;
  changedByName: string;
  changedAtUtc: string;
  comment: string | null;
}

export interface RequestDetail extends RequestSummary {
  requesterId: number;
  budgetHolderName: string;
  budgetHolderEmail: string;
  sinkRequired: boolean;
  clinicalCouchRequired: boolean;
  additionalRequirements: string | null;
  termsAcceptedAtUtc: string;
  decidedByName: string | null;
  decidedAtUtc: string | null;
  decisionComment: string | null;
  history: StatusChange[];
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CreateRequestPayload {
  costCode: string;
  budgetHolderName: string;
  budgetHolderEmail: string;
  buildingId: number;
  start: string;
  end: string;
  sinkRequired: boolean;
  clinicalCouchRequired: boolean;
  additionalRequirements: string | null;
  termsAccepted: boolean;
}

export interface AdminRequestQuery {
  status?: RequestStatus | '';
  search?: string;
  sortBy?: RequestSortField;
  descending?: boolean;
  page?: number;
  pageSize?: number;
}
