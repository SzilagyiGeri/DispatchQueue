export interface Dispatcher {
  id: string;
  name: string;
}

export interface Job {
  id: string;
  title: string;
  ownerId: string | null;
  ownerName: string | null;
}

export interface ClaimResponse {
  outcome: 'claimed' | 'alreadyClaimed';
  jobId: string;
  ownerId: string | null;
  ownerName: string | null;
  message: string | null;
}
