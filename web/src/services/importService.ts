import type { SpreadsheetImportPreview, SpreadsheetImportResult } from '@/models/spreadsheetImport'
import { api } from './api'

const base = (workspaceId: number) => `/workspaces/${workspaceId}/import`

function form(file: File, options?: { replace: boolean; onlyUntilCurrentMonth: boolean }) {
  const data = new FormData()
  data.append('file', file)
  if (options) {
    data.append('replace', String(options.replace))
    data.append('onlyUntilCurrentMonth', String(options.onlyUntilCurrentMonth))
  }
  return data
}

export const importService = {
  preview: (workspaceId: number, file: File) => api.post<SpreadsheetImportPreview>(`${base(workspaceId)}/preview`, form(file)),
  run: (workspaceId: number, file: File, options: { replace: boolean; onlyUntilCurrentMonth: boolean }) =>
    api.post<SpreadsheetImportResult>(base(workspaceId), form(file, options)),
}
