using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using YulsnApiClient.Models.V1;

namespace YulsnApiClient.Client
{
    partial class YulsnClient
    {
        public Task<T> GetContactByIdAsync<T>(int id) where T : YulsnContact =>
            SendAsync<T>($"api/v1/Contacts/{id}");

        /// <summary>
        /// Get contact as Dictionary
        /// </summary>
        /// <typeparam name="T">The type of the Value part in the returned dictionary. Key is of the type string</typeparam>
        /// <param name="id">Id of the contact</param>
        /// <returns></returns>
        public Task<Dictionary<string, T>> GetContactAsDictionaryByIdAsync<T>(int id) =>
            SendAsync<Dictionary<string, T>>($"api/v1/Contacts/{id}");

        public Task<Dictionary<string, T>> GetContactAsDictionaryBySecretAsync<T>(string secret, string ip = null) =>
            SendAsync<Dictionary<string, T>>($"api/v1/Contacts?secret={WebUtility.UrlEncode(secret) + (ip != null ? $"&ip={WebUtility.UrlEncode(ip)}" : "")}");

        public Task<Dictionary<string, T>> GetContactAsDictionaryByEmailAsync<T>(string email) =>
            SendAsync<Dictionary<string, T>>($"api/v1/Contacts?email={WebUtility.UrlEncode(email)}");

        public Task<Dictionary<string, T>> GetContactAsDictionaryByPhoneAsync<T>(string phone) =>
            SendAsync<Dictionary<string, T>>($"api/v1/Contacts?phone={WebUtility.UrlEncode(phone)}");

        /// <summary>
        /// Will return contact by its secret or null if the contact was not found.
        /// </summary>
        /// <param name="secret">Contact secret</param>
        /// <param name="ip">If provided - it will be used for brute force protection</param>
        /// <returns></returns>
        public Task<T> GetContactBySecretAsync<T>(string secret, string ip = null) where T : YulsnContact =>
            SendAsync<T>($"api/v1/Contacts?secret={WebUtility.UrlEncode(secret) + (ip != null ? $"&ip={WebUtility.UrlEncode(ip)}" : "")}");

        public Task<T> GetContactByEmailAsync<T>(string email) where T : YulsnContact =>
            SendAsync<T>($"api/v1/Contacts?email={WebUtility.UrlEncode(email)}");

        public Task<T> GetContactByPhoneAsync<T>(string phone) where T : YulsnContact =>
            SendAsync<T>($"api/v1/Contacts?phone={WebUtility.UrlEncode(phone)}");

        /// <summary>Will return a contact by a field and value</summary>
        /// <param name="field">Name of the field</param>
        /// <param name="value">Value of the field</param>
        /// <returns></returns>
        public Task<List<T>> GetContactByFieldValueAsync<T>(string field, string value) where T : YulsnContact =>
            SendAsync<List<T>>($"api/v1/Contacts?field={WebUtility.UrlEncode(field)}&value={WebUtility.UrlEncode(value)}");

        public Task<T> UpdateContactAsync<T>(int id, Dictionary<string, object> updateFields) where T : YulsnContact =>
            SendAsync<T>(new HttpMethod("PATCH"), $"api/v1/Contacts/{id}", updateFields);

        public Task<YulsnUpdateContactsResult> UpdateContactsAsync(YulsnUpdateContacts updateContacts) =>
            SendAsync<YulsnUpdateContactsResult>(new HttpMethod("PATCH"), $"api/v1/Contacts", updateContacts);

        public Task DeleteContactAsync(int id) =>
            SendAsync<object>(HttpMethod.Delete, $"api/v1/Contacts/{id}");

        public Task<R> CreateContactAsync<T, R>(T contact) where T : YulsnCreateContact where R : YulsnContact =>
            SendAsync<R>(HttpMethod.Post, $"api/v1/Contacts", contact);

        public Task<T> LoginContactAsync<T>(int id, YulsnLoginContact loginContact) where T : YulsnContact =>
            SendAsync<T>(HttpMethod.Post, $"api/v1/Contacts/{id}/login", loginContact);

        public Task SetContactPasswordAsync(int id, string newPassword) =>
            SendAsync<object>(HttpMethod.Post, $"api/v1/Contacts/{id}/SetPassword", new { NewPassword = newPassword });

        public Task UnblockEmailAsync(int id) =>
            SendAsync<object>(HttpMethod.Post, $"api/v1/Contacts/{id}/UnblockEmail");

        // The same reads with a per-call API version. Without the argument a read goes to v1, as it always has.
        // With YulsnApiVersion.V2 it goes to api/v2/{AccountId}/Contacts (AccountId must be set), returns the same
        // fields, needs the ReadContacts permission, and a rejected request throws ProblemDetails instead of
        // YulsnRequestException.

        /// <summary>Gets the contact with this id from v1 or v2.</summary>
        /// <returns>The contact, or null (default) when no contact has that id.</returns>
        public Task<T> GetContactByIdAsync<T>(int id, YulsnApiVersion apiVersion) where T : YulsnContact =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<T>(contactByIdV2Url(id), YulsnApiVersion.V2) : GetContactByIdAsync<T>(id);

        /// <summary>Gets the contact with this id from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, T>> GetContactAsDictionaryByIdAsync<T>(int id, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<Dictionary<string, T>>(contactByIdV2Url(id), YulsnApiVersion.V2) : GetContactAsDictionaryByIdAsync<T>(id);

        /// <summary>
        /// Gets the contact with this secret from v1 or v2. There is no ip for brute force protection: use
        /// <see cref="GetContactBySecretAsync{T}(string, string)"/> for that (v1 only).
        /// </summary>
        /// <returns>The contact, or null (default) when no contact has that secret.</returns>
        public Task<T> GetContactBySecretAsync<T>(string secret, YulsnApiVersion apiVersion) where T : YulsnContact =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<T>(contactBySecretV2Url(secret), YulsnApiVersion.V2) : GetContactBySecretAsync<T>(secret);

        /// <summary>Gets the contact with this secret from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, T>> GetContactAsDictionaryBySecretAsync<T>(string secret, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<Dictionary<string, T>>(contactBySecretV2Url(secret), YulsnApiVersion.V2) : GetContactAsDictionaryBySecretAsync<T>(secret);

        /// <summary>
        /// Gets the contact with this email from v1 or v2. On v2 the email goes in the body of a POST, not the URL,
        /// so it stays out of access logs.
        /// </summary>
        /// <returns>The contact, or null (default) when no contact has that email.</returns>
        public Task<T> GetContactByEmailAsync<T>(string email, YulsnApiVersion apiVersion) where T : YulsnContact =>
            apiVersion == YulsnApiVersion.V2 ? contactByEmailV2Async<T>(email) : GetContactByEmailAsync<T>(email);

        /// <summary>Gets the contact with this email from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, T>> GetContactAsDictionaryByEmailAsync<T>(string email, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? contactByEmailV2Async<Dictionary<string, T>>(email) : GetContactAsDictionaryByEmailAsync<T>(email);

        /// <summary>
        /// Gets the contact with this phone from v1 or v2. On v2 the phone goes in the body of a POST, not the URL,
        /// so it stays out of access logs, and is matched exactly as stored (without PhoneCountryCode).
        /// </summary>
        /// <returns>The contact, or null (default) when no contact has that phone.</returns>
        public Task<T> GetContactByPhoneAsync<T>(string phone, YulsnApiVersion apiVersion) where T : YulsnContact =>
            apiVersion == YulsnApiVersion.V2 ? contactByPhoneV2Async<T>(phone) : GetContactByPhoneAsync<T>(phone);

        /// <summary>Gets the contact with this phone from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, T>> GetContactAsDictionaryByPhoneAsync<T>(string phone, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? contactByPhoneV2Async<Dictionary<string, T>>(phone) : GetContactAsDictionaryByPhoneAsync<T>(phone);

        private string contactByIdV2Url(int id) =>
            $"api/v2/{AccountId}/Contacts/{id}";

        private string contactBySecretV2Url(string secret) =>
            $"api/v2/{AccountId}/Contacts/Secret/{Uri.EscapeDataString(secret ?? string.Empty)}";

        private Task<T> contactByEmailV2Async<T>(string email) =>
            SendAsync<T>(HttpMethod.Post, $"api/v2/{AccountId}/Contacts/Email/Lookup", new Models.V2.YulsnContactEmailLookupRequest { Email = email }, YulsnApiVersion.V2);

        private Task<T> contactByPhoneV2Async<T>(string phone) =>
            SendAsync<T>(HttpMethod.Post, $"api/v2/{AccountId}/Contacts/Phone/Lookup", new Models.V2.YulsnContactPhoneLookupRequest { Phone = phone }, YulsnApiVersion.V2);
    }
}