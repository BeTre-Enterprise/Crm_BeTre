/* eslint-disable */

import { AttachmentMetadataDto } from '../models/attachment-metadata-dto';
export interface PagedAttachmentMetadata {
  items?: Array<AttachmentMetadataDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
